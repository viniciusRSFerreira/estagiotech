using EstagioTech.Api.Helpers;
using EstagioTech.Api.Models;
using HtmlAgilityPack;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace EstagioTech.Api.Crawlers;

public partial class NubeCrawler : ICrawlerProvider
{
    private const string SourceName = "Nube";
    private const string BaseUrl = "https://www.nube.com.br";
    private const string ListingUrl = $"{BaseUrl}/vagas-de-estagio/tecnologia-da-informacao-ti";
    private static readonly string[] DescriptionFields = ["atuacao", "atividades", "observacoes_oe", "porte", "ramo_empresa"];
    private static readonly string[] RequirementFields = ["requisitos", "requisitos_especificos", "conhecimentos", "idiomas", "registro_profissional", "conducao", "cnh"];
    private static readonly string[] BenefitFields = ["observacoes_beneficios", "beneficios"];
    private static readonly Dictionary<string, string> StackKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        ["c#"] = "C#",
        [".net"] = ".NET",
        ["asp.net"] = "ASP.NET",
        ["java"] = "Java",
        ["spring"] = "Spring",
        ["javascript"] = "JavaScript",
        ["typescript"] = "TypeScript",
        ["node"] = "Node.js",
        ["react"] = "React",
        ["angular"] = "Angular",
        ["vue"] = "Vue",
        ["python"] = "Python",
        ["django"] = "Django",
        ["flask"] = "Flask",
        ["php"] = "PHP",
        ["laravel"] = "Laravel",
        ["sql"] = "SQL",
        ["mysql"] = "MySQL",
        ["postgres"] = "PostgreSQL",
        ["oracle"] = "Oracle",
        ["mongodb"] = "MongoDB",
        ["aws"] = "AWS",
        ["azure"] = "Azure",
        ["gcp"] = "GCP",
        ["docker"] = "Docker",
        ["kubernetes"] = "Kubernetes",
        ["linux"] = "Linux",
        ["excel"] = "Excel",
        ["power bi"] = "Power BI",
        ["sap"] = "SAP",
        ["figma"] = "Figma",
        ["git"] = "Git"
    };

    private readonly HttpClient _httpClient;

    string ICrawlerProvider.SourceName => SourceName;

    public NubeCrawler(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<Job>> CrawlAsync()
    {
        var jobs = new List<Job>();

        try
        {
            using var request = CreateBrowserRequest(ListingUrl);
            using var response = await _httpClient.SendAsync(request);

            Console.WriteLine($"[{SourceName}] Status code da pagina: {(int)response.StatusCode} ({response.StatusCode})");

            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine($"[{SourceName}] Fonte bloqueou ou recusou a requisicao da pagina. Retornando lista vazia.");
                return jobs;
            }

            var html = await response.Content.ReadAsStringAsync();

            Console.WriteLine($"[{SourceName}] HTML carregado com sucesso.");
            Console.WriteLine($"[{SourceName}] Tamanho do HTML: {html.Length}");

            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            var groupingId = doc.DocumentNode.SelectSingleNode("//input[@id='id_agrupamento']")
                ?.GetAttributeValue("value", string.Empty)
                .Trim();

            var groupingUrl = doc.DocumentNode.SelectSingleNode("//input[@id='url_agrupamento']")
                ?.GetAttributeValue("value", string.Empty)
                .Trim();

            if (string.IsNullOrWhiteSpace(groupingId) || string.IsNullOrWhiteSpace(groupingUrl))
            {
                Console.WriteLine($"[{SourceName}] Nao foi possivel localizar os dados de agrupamento.");
                return jobs;
            }

            var groupingSlug = groupingUrl.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            if (string.IsNullOrWhiteSpace(groupingSlug))
            {
                Console.WriteLine($"[{SourceName}] Nao foi possivel montar o endpoint JSON. url_agrupamento='{groupingUrl}'");
                return jobs;
            }

            var jobsJsonUrl = $"{BaseUrl}/vagas/{groupingId}/agrupamento/{groupingSlug}/json";
            Console.WriteLine($"[{SourceName}] Endpoint JSON identificado: {jobsJsonUrl}");

            using var jsonRequest = CreateBrowserRequest(jobsJsonUrl);
            using var jsonResponse = await _httpClient.SendAsync(jsonRequest);

            Console.WriteLine($"[{SourceName}] Status code do JSON: {(int)jsonResponse.StatusCode} ({jsonResponse.StatusCode})");

            if (!jsonResponse.IsSuccessStatusCode)
            {
                Console.WriteLine($"[{SourceName}] Fonte bloqueou ou recusou a requisicao do JSON. Retornando lista vazia.");
                return jobs;
            }

            var jobsJson = await jsonResponse.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(jobsJson);

            if (!document.RootElement.TryGetProperty("dict_por_id_vaga", out var jobsById) ||
                jobsById.ValueKind != JsonValueKind.Object)
            {
                Console.WriteLine($"[{SourceName}] Nenhum bloco dict_por_id_vaga encontrado.");
                return jobs;
            }

            Console.WriteLine($"[{SourceName}] Quantidade de nodes encontrados: {jobsById.EnumerateObject().Count()}");

            var seenUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var item in jobsById.EnumerateObject())
            {
                if (!item.Value.TryGetProperty("view", out var view) || view.ValueKind != JsonValueKind.Object)
                    continue;

                var title = CleanTitle(GetString(view, "titulo"));
                var city = GetString(view, "cidade");
                var salaryText = GetString(view, "bolsa_valor");
                var relativeUrl = GetString(view, "url");

                if (string.IsNullOrWhiteSpace(title) || title.Length < 5)
                    continue;

                if (string.IsNullOrWhiteSpace(relativeUrl) ||
                    relativeUrl == "#" ||
                    !relativeUrl.StartsWith("/detalhes-vaga/", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!Uri.TryCreate(new Uri(BaseUrl), relativeUrl, out var absoluteUrl))
                    continue;

                var fullUrl = absoluteUrl.ToString();
                if (!seenUrls.Add(fullUrl))
                    continue;

                var cleanCity = string.IsNullOrWhiteSpace(city) ? "Nao informado" : city.Trim();
                var cleanSalary = string.IsNullOrWhiteSpace(salaryText) ? 0 : ParseSalary(salaryText);
                var local = GetString(view, "local");
                var detailData = await TryGetDetailDataAsync(fullUrl, title, cleanCity, local, salaryText);

                jobs.Add(new Job
                {
                    Title = title.Trim(),
                    Company = SourceName,
                    City = cleanCity,
                    State = "N/A",
                    Area = "dev",
                    Mode = DetectMode(view),
                    Salary = cleanSalary,
                    Description = detailData.Description,
                    Source = SourceName,
                    Url = fullUrl,
                    Logo = "NU",
                    LogoColor = "#1E88E5",
                    PublishedAt = DateTime.UtcNow,
                    Featured = false,
                    Stack = detailData.Stack,
                    Requirements = detailData.Requirements
                });
            }

            Console.WriteLine($"[{SourceName}] Quantidade de vagas convertidas: {jobs.Count}");
            return jobs;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[{SourceName}] Erro ao executar crawler: {ex.Message}");
            return jobs;
        }
    }

    private async Task<JobDetailData> TryGetDetailDataAsync(string fullUrl, string title, string city, string local, string salaryText)
    {
        var fallbackDescription = BuildFallbackDescription(title, city, local, salaryText);
        var detailData = new JobDetailData
        {
            Description = fallbackDescription
        };

        try
        {
            using var detailPageRequest = CreateBrowserRequest(fullUrl);
            using var detailPageResponse = await _httpClient.SendAsync(detailPageRequest);

            Console.WriteLine($"[{SourceName}] Detalhe {fullUrl} retornou {(int)detailPageResponse.StatusCode} ({detailPageResponse.StatusCode})");

            if (detailPageResponse.IsSuccessStatusCode)
            {
                var detailHtml = await detailPageResponse.Content.ReadAsStringAsync();
                TryEnrichFromDetailHtml(detailHtml, detailData);
            }

            if (!TryParseDetailRoute(fullUrl, out var jobId, out var slug))
                return FinalizeDetailData(detailData, title, fallbackDescription);

            var apiUrl = $"{BaseUrl}/api/portal/buscar-detalhes-vaga/json?id_vaga={Uri.EscapeDataString(jobId)}&titulo={Uri.EscapeDataString(slug)}";
            using var detailApiRequest = CreateBrowserRequest(apiUrl, "application/json, text/plain, */*");
            detailApiRequest.Headers.TryAddWithoutValidation("X-Requested-With", "XMLHttpRequest");
            detailApiRequest.Headers.Remove("Referer");
            detailApiRequest.Headers.TryAddWithoutValidation("Referer", fullUrl);

            using var detailApiResponse = await _httpClient.SendAsync(detailApiRequest);

            Console.WriteLine($"[{SourceName}] API de detalhe {jobId} retornou {(int)detailApiResponse.StatusCode} ({detailApiResponse.StatusCode})");

            if (!detailApiResponse.IsSuccessStatusCode)
            {
                Console.WriteLine($"[{SourceName}] Nao foi possivel enriquecer a vaga {jobId}. Mantendo dados basicos.");
                return FinalizeDetailData(detailData, title, fallbackDescription);
            }

            var detailJson = await detailApiResponse.Content.ReadAsStringAsync();
            TryEnrichFromDetailJson(detailJson, detailData);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[{SourceName}] Falha ao enriquecer detalhes de '{fullUrl}': {ex.Message}");
        }

        return FinalizeDetailData(detailData, title, fallbackDescription);
    }

    private static JobDetailData FinalizeDetailData(JobDetailData detailData, string title, string fallbackDescription)
    {
        detailData.Requirements = detailData.Requirements
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        detailData.Stack = detailData.Stack
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (string.IsNullOrWhiteSpace(detailData.Description))
            detailData.Description = fallbackDescription;

        if (detailData.Stack.Count == 0)
        {
            detailData.Stack = InferStack($"{title}\n{detailData.Description}\n{string.Join("\n", detailData.Requirements)}");
        }

        return detailData;
    }

    private static bool TryParseDetailRoute(string fullUrl, out string jobId, out string slug)
    {
        jobId = string.Empty;
        slug = string.Empty;

        var match = DetailRouteRegex().Match(fullUrl);
        if (!match.Success)
            return false;

        jobId = match.Groups["id"].Value;
        slug = match.Groups["slug"].Value;
        return !string.IsNullOrWhiteSpace(jobId) && !string.IsNullOrWhiteSpace(slug);
    }

    private static void TryEnrichFromDetailHtml(string detailHtml, JobDetailData detailData)
    {
        if (string.IsNullOrWhiteSpace(detailHtml))
            return;

        var doc = new HtmlDocument();
        doc.LoadHtml(detailHtml);

        var metaDescription = doc.DocumentNode.SelectSingleNode("//meta[@name='description']")
            ?.GetAttributeValue("content", string.Empty);

        var cleaned = CleanHtmlText(metaDescription);
        if (!string.IsNullOrWhiteSpace(cleaned) && cleaned.Length > detailData.Description.Length)
            detailData.Description = cleaned;
    }

    private static void TryEnrichFromDetailJson(string detailJson, JobDetailData detailData)
    {
        if (string.IsNullOrWhiteSpace(detailJson))
            return;

        try
        {
            using var document = JsonDocument.Parse(detailJson);
            var root = document.RootElement;

            if (!root.TryGetProperty("status", out var statusElement) || statusElement.GetInt32() != 200)
                return;

            if (!root.TryGetProperty("param", out var param) || param.ValueKind != JsonValueKind.Object)
                return;

            var descriptionParts = new List<string>();
            var requirementParts = new List<string>();
            var benefitParts = new List<string>();

            CollectFieldTexts(param, DescriptionFields, descriptionParts);
            CollectFieldTexts(param, RequirementFields, requirementParts);
            CollectFieldTexts(param, BenefitFields, benefitParts);

            if (descriptionParts.Count > 0)
            {
                var combinedDescription = string.Join("\n\n", descriptionParts.Distinct(StringComparer.OrdinalIgnoreCase));
                if (!string.IsNullOrWhiteSpace(combinedDescription))
                    detailData.Description = combinedDescription;
            }

            detailData.Requirements.AddRange(SplitIntoItems(requirementParts));

            if (benefitParts.Count > 0 && !string.IsNullOrWhiteSpace(detailData.Description))
            {
                detailData.Description = $"{detailData.Description}\n\nBeneficios:\n- {string.Join("\n- ", SplitIntoItems(benefitParts))}";
            }

            detailData.Stack.AddRange(InferStack($"{detailData.Description}\n{string.Join("\n", detailData.Requirements)}"));
        }
        catch
        {
            // Mantem os dados basicos se o JSON vier bloqueado ou invalido.
        }
    }

    private static void CollectFieldTexts(JsonElement element, IEnumerable<string> targetFields, List<string> output)
    {
        var targets = targetFields.ToHashSet(StringComparer.OrdinalIgnoreCase);
        CollectFieldTextsRecursive(element, targets, output);
    }

    private static void CollectFieldTextsRecursive(JsonElement element, HashSet<string> targets, List<string> output)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (targets.Contains(property.Name))
                {
                    CollectReadableText(property.Value, output);
                }

                CollectFieldTextsRecursive(property.Value, targets, output);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                CollectFieldTextsRecursive(item, targets, output);
            }
        }
    }

    private static void CollectReadableText(JsonElement element, List<string> output)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.String:
                AddIfPresent(output, element.GetString());
                break;

            case JsonValueKind.Object:
                foreach (var propertyName in new[] { "titulo", "texto", "descricao", "texto_auxiliar" })
                {
                    if (element.TryGetProperty(propertyName, out var propertyValue) && propertyValue.ValueKind == JsonValueKind.String)
                    {
                        AddIfPresent(output, propertyValue.GetString());
                    }
                }

                foreach (var property in element.EnumerateObject())
                {
                    CollectReadableText(property.Value, output);
                }
                break;

            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    CollectReadableText(item, output);
                }
                break;
        }
    }

    private static void AddIfPresent(List<string> output, string? value)
    {
        var cleaned = CleanHtmlText(value);
        if (!string.IsNullOrWhiteSpace(cleaned))
            output.Add(cleaned);
    }

    private static List<string> SplitIntoItems(IEnumerable<string> rawValues)
    {
        return rawValues
            .SelectMany(value => value
                .Split(['\r', '\n', ';', '\u2022'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Select(CleanHtmlText)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static List<string> InferStack(string text)
    {
        var normalized = text.ToLowerInvariant();
        return StackKeywords
            .Where(keyword => normalized.Contains(keyword.Key, StringComparison.OrdinalIgnoreCase))
            .Select(keyword => keyword.Value)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string CleanHtmlText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var htmlDoc = new HtmlDocument();
        htmlDoc.LoadHtml(value);
        var text = HtmlEntity.DeEntitize(htmlDoc.DocumentNode.InnerText ?? string.Empty);

        return Regex.Replace(text, @"\s+", " ").Trim();
    }

    private static string BuildFallbackDescription(string title, string city, string local, string salaryText)
    {
        var parts = new List<string> { title };

        if (!string.IsNullOrWhiteSpace(local))
            parts.Add(local.Trim());
        else if (!string.IsNullOrWhiteSpace(city))
            parts.Add(city.Trim());

        if (!string.IsNullOrWhiteSpace(salaryText))
            parts.Add($"Bolsa: {salaryText.Trim()}");

        return string.Join(" | ", parts);
    }

    private static HttpRequestMessage CreateBrowserRequest(string url, string accept = "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,image/apng,*/*;q=0.8")
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);

        request.Headers.TryAddWithoutValidation("User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36");
        request.Headers.TryAddWithoutValidation("Accept", accept);
        request.Headers.TryAddWithoutValidation("Accept-Language",
            "pt-BR,pt;q=0.9,en-US;q=0.8,en;q=0.7");
        request.Headers.TryAddWithoutValidation("Referer", BaseUrl + "/");

        return request;
    }

    private static string GetString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var property) || property.ValueKind == JsonValueKind.Null)
            return string.Empty;

        return property.GetString()?.Trim() ?? string.Empty;
    }

    private static string CleanTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            return string.Empty;

        var cleaned = TextHelper.CleanTitle(title);
        if (!string.Equals(title, cleaned, StringComparison.Ordinal))
            Console.WriteLine($"[{SourceName}] Title normalized: '{title}' -> '{cleaned}'");

        return cleaned;
    }

    private static decimal ParseSalary(string salaryText)
    {
        var sanitized = salaryText
            .Replace("R$", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace(".", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace(",", ".", StringComparison.OrdinalIgnoreCase)
            .Trim();

        return decimal.TryParse(sanitized, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var salary)
            ? salary
            : 0;
    }

    private static string DetectMode(JsonElement view)
    {
        if (view.TryGetProperty("selo", out var badges) && badges.ValueKind == JsonValueKind.Array)
        {
            var values = badges.EnumerateArray()
                .Where(item => item.ValueKind == JsonValueKind.String)
                .Select(item => item.GetString())
                .Where(item => !string.IsNullOrWhiteSpace(item))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (values.Contains("hibrido"))
                return "hibrido";

            if (values.Contains("home_office"))
                return "remoto";
        }

        return "presencial";
    }

    [GeneratedRegex(@"/detalhes-vaga/(?<id>\d+)/(?<slug>[^/?#]+)", RegexOptions.Compiled | RegexOptions.IgnoreCase)]
    private static partial Regex DetailRouteRegex();

    private sealed class JobDetailData
    {
        public string Description { get; set; } = string.Empty;
        public List<string> Requirements { get; set; } = new();
        public List<string> Stack { get; set; } = new();
    }
}
