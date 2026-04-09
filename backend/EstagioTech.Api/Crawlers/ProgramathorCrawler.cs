using EstagioTech.Api.Helpers;
using EstagioTech.Api.Models;
using HtmlAgilityPack;
using System.Globalization;
using System.Text;

namespace EstagioTech.Api.Crawlers;

public class ProgramathorCrawler : ICrawlerProvider
{
    private const string SourceName = "Programathor";
    private const string BaseUrl = "https://programathor.com.br";
    private readonly HttpClient _httpClient;

    string ICrawlerProvider.SourceName => SourceName;

    public ProgramathorCrawler(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<Job>> CrawlAsync()
    {
        var jobs = new List<Job>();

        var url = $"{BaseUrl}/jobs?contract_type=Est%C3%A1gio";
        var html = await _httpClient.GetStringAsync(url);

        Console.WriteLine($"[{SourceName}] HTML carregado com sucesso.");
        Console.WriteLine($"[{SourceName}] Tamanho do HTML: {html.Length}");

        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        var links = doc.DocumentNode.SelectNodes("//a[@href]");

        if (links == null)
        {
            Console.WriteLine($"[{SourceName}] Nenhum link encontrado.");
            return jobs;
        }

        Console.WriteLine($"[{SourceName}] Quantidade total de links encontrados: {links.Count}");

        var seenUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var link in links)
        {
            var href = link.GetAttributeValue("href", string.Empty).Trim();
            var cleanText = NormalizeText(HtmlEntity.DeEntitize(link.InnerText));

            if (string.IsNullOrWhiteSpace(href))
            {
                LogDiscard("href vazio", href, cleanText);
                continue;
            }

            if (string.IsNullOrWhiteSpace(cleanText))
            {
                LogDiscard("titulo vazio", href, cleanText);
                continue;
            }

            if (cleanText.Contains("Vencida", StringComparison.OrdinalIgnoreCase))
            {
                LogDiscard("vaga vencida", href, cleanText);
                continue;
            }

            var isJobLink =
                href.Contains("/job", StringComparison.OrdinalIgnoreCase) ||
                href.Contains("/jobs/", StringComparison.OrdinalIgnoreCase);

            if (!isJobLink)
            {
                LogDiscard("link nao parece vaga", href, cleanText);
                continue;
            }

            if (!ContainsInternshipKeyword(cleanText))
            {
                LogDiscard("texto sem indicativo de estagio", href, cleanText);
                continue;
            }

            if (!TryBuildAbsoluteUrl(href, out var fullUrl))
            {
                LogDiscard("url invalida", href, cleanText);
                continue;
            }

            if (!seenUrls.Add(fullUrl))
            {
                LogDiscard("url duplicada na pagina", fullUrl, cleanText);
                continue;
            }

            var title = CleanTitle(ExtractTitle(cleanText));
            if (!IsValidTitle(title))
            {
                LogDiscard("titulo generico ou muito curto", fullUrl, cleanText);
                continue;
            }

            jobs.Add(new Job
            {
                Title = title,
                Company = "ProgramaThor",
                City = "Remoto",
                State = "N/A",
                Area = "dev",
                Mode = "remoto",
                Salary = 0,
                Description = cleanText,
                Source = SourceName,
                Url = fullUrl,
                Logo = "PT",
                LogoColor = "#4A9EFF",
                PublishedAt = DateTime.UtcNow,
                Featured = false,
                Stack = new List<string>(),
                Requirements = new List<string>()
            });
        }

        Console.WriteLine($"[{SourceName}] Quantidade de vagas convertidas: {jobs.Count}");

        return jobs;
    }

    private static string NormalizeText(string value)
    {
        return string.Join(" ", value
            .Split(new[] { '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Trim();
    }

    private static bool ContainsInternshipKeyword(string text)
    {
        var normalized = NormalizeForComparison(text);
        return normalized.Contains("estagio", StringComparison.Ordinal) ||
               normalized.Contains("estagiario", StringComparison.Ordinal);
    }

    private static bool TryBuildAbsoluteUrl(string href, out string fullUrl)
    {
        fullUrl = string.Empty;

        if (!Uri.TryCreate(new Uri(BaseUrl), href, out var uri))
            return false;

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            return false;

        fullUrl = uri.ToString();
        return true;
    }

    private static string ExtractTitle(string cleanText)
    {
        var separators = new[] { " - ", " | ", " em " };
        var title = cleanText;

        foreach (var separator in separators)
        {
            var index = title.IndexOf(separator, StringComparison.OrdinalIgnoreCase);
            if (index > 0)
            {
                title = title[..index];
                break;
            }
        }

        title = title.Trim(' ', '-', '|', ':');
        return title.Length > 120 ? title[..120].Trim() : title;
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

    private static bool IsValidTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length < 8)
            return false;

        var normalizedTitle = NormalizeForComparison(title);
        var invalidTitles = new[]
        {
            "Estagio",
            "Estagiario",
            "vaga de estagio"
        };

        return !invalidTitles.Contains(normalizedTitle, StringComparer.Ordinal);
    }

    private static void LogDiscard(string reason, string href, string title)
    {
        var preview = string.IsNullOrWhiteSpace(title) ? "<sem titulo>" : title;
        if (preview.Length > 80)
            preview = preview[..80];

        Console.WriteLine($"[{SourceName}] Descartando item: {reason}. href='{href}', titulo='{preview}'");
    }

    private static string NormalizeForComparison(string value)
    {
        var normalized = value.Normalize(NormalizationForm.FormD);
        var buffer = new char[normalized.Length];
        var index = 0;

        foreach (var character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                continue;

            buffer[index++] = char.ToLowerInvariant(character);
        }

        return new string(buffer, 0, index);
    }
}
