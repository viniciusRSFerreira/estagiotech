using EstagioTech.Api.Crawlers;
using EstagioTech.Api.Data;
using EstagioTech.Api.Helpers;
using EstagioTech.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EstagioTech.Api.Services;

public class CrawlerService : ICrawlerService
{
    private readonly IEnumerable<ICrawlerProvider> _providers;
    private readonly AppDbContext _context;

    public CrawlerService(IEnumerable<ICrawlerProvider> providers, AppDbContext context)
    {
        _providers = providers;
        _context = context;
    }

    public async Task<int> RunAsync()
    {
        var newJobs = 0;
        var existingUrls = await _context.Jobs
            .AsNoTracking()
            .Select(job => job.Url)
            .Where(url => !string.IsNullOrWhiteSpace(url))
            .ToListAsync();

        var knownUrls = existingUrls
            .Select(NormalizeUrlForComparison)
            .Where(url => !string.IsNullOrWhiteSpace(url))
            .ToHashSet(StringComparer.Ordinal);

        foreach (var provider in _providers)
        {
            var sourceName = GetSourceName(provider);
            var stats = new ProviderRunStats();
            List<Models.Job> jobs;

            try
            {
                jobs = await provider.CrawlAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CrawlerService] Fonte '{sourceName}' falhou durante a execucao: {ex.Message}");
                continue;
            }

            stats.Returned = jobs.Count;
            Console.WriteLine($"[CrawlerService] Fonte '{sourceName}' retornou {stats.Returned} vagas.");

            foreach (var job in jobs)
            {
                if (!TryNormalizeAndValidateJob(job, out var normalizedUrl, out var discardReason))
                {
                    stats.Discard(discardReason);
                    continue;
                }

                if (!knownUrls.Add(normalizedUrl))
                {
                    stats.Discard("url duplicada");
                    continue;
                }

                _context.Jobs.Add(job);
                stats.Saved++;
                newJobs++;
            }

            Console.WriteLine(
                $"[CrawlerService] Fonte '{sourceName}' concluida. retornadas={stats.Returned}, salvas={stats.Saved}, descartadas={stats.Discarded}, motivo_principal='{stats.MainDiscardReason}'.");
        }

        await _context.SaveChangesAsync();
        return newJobs;
    }

    private static string GetSourceName(ICrawlerProvider provider)
    {
        return string.IsNullOrWhiteSpace(provider.SourceName)
            ? provider.GetType().Name
            : provider.SourceName.Trim();
    }

    private static bool TryNormalizeAndValidateJob(Models.Job job, out string normalizedUrl, out string reason)
    {
        normalizedUrl = string.Empty;

        if (string.IsNullOrWhiteSpace(job.Title))
        {
            reason = "titulo vazio";
            return false;
        }

        job.Title = TextHelper.NormalizeWhitespace(job.Title);
        if (job.Title.Length < 8)
        {
            reason = "titulo muito curto";
            return false;
        }

        var normalizedTitle = TextHelper.NormalizeForComparison(job.Title);
        var invalidTitles = new[]
        {
            "estagio",
            "estagiario",
            "vaga de estagio",
            "oportunidade de estagio"
        };

        if (invalidTitles.Contains(normalizedTitle, StringComparer.Ordinal))
        {
            reason = "titulo generico";
            return false;
        }

        if (string.IsNullOrWhiteSpace(job.Url))
        {
            reason = "url vazia";
            return false;
        }

        if (!Uri.TryCreate(job.Url.Trim(), UriKind.Absolute, out var parsedUrl) ||
            (parsedUrl.Scheme != Uri.UriSchemeHttp && parsedUrl.Scheme != Uri.UriSchemeHttps))
        {
            reason = "url invalida";
            return false;
        }

        job.Url = parsedUrl.ToString();
        normalizedUrl = NormalizeUrlForComparison(job.Url);

        if (string.IsNullOrWhiteSpace(normalizedUrl))
        {
            reason = "url invalida";
            return false;
        }

        var originalDescription = job.Description;
        job.Description = TextHelper.CleanDescription(job.Description);
        if (!string.IsNullOrWhiteSpace(originalDescription) && string.IsNullOrWhiteSpace(job.Description))
            Console.WriteLine($"[CrawlerService] Description descartada por baixa qualidade. titulo='{job.Title}'");

        var originalRequirements = job.Requirements ?? [];
        job.Requirements = TextHelper.CleanRequirements(originalRequirements);
        if (originalRequirements.Count > 0 && job.Requirements.Count == 0)
            Console.WriteLine($"[CrawlerService] Requirements descartados por baixa qualidade. titulo='{job.Title}'");

        job.Source = TextHelper.NormalizeWhitespace(job.Source);
        job.Company = TextHelper.NormalizeWhitespace(job.Company);
        job.City = TextHelper.NormalizeWhitespace(job.City);
        job.State = TextHelper.NormalizeWhitespace(job.State);
        job.Area = TextHelper.NormalizeWhitespace(job.Area);
        job.Mode = TextHelper.NormalizeWhitespace(job.Mode);

        reason = string.Empty;
        return true;
    }

    private static string NormalizeUrlForComparison(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        return value.Trim().TrimEnd('/').ToLowerInvariant();
    }

    private sealed class ProviderRunStats
    {
        private readonly Dictionary<string, int> _discardReasons = new(StringComparer.OrdinalIgnoreCase);

        public int Returned { get; set; }
        public int Saved { get; set; }
        public int Discarded { get; private set; }
        public string MainDiscardReason => _discardReasons.Count == 0
            ? "nenhum"
            : _discardReasons.OrderByDescending(item => item.Value).ThenBy(item => item.Key, StringComparer.OrdinalIgnoreCase).First().Key;

        public void Discard(string reason)
        {
            Discarded++;

            var normalizedReason = string.IsNullOrWhiteSpace(reason) ? "descartada sem motivo informado" : reason.Trim();
            _discardReasons.TryGetValue(normalizedReason, out var current);
            _discardReasons[normalizedReason] = current + 1;
        }
    }
}
