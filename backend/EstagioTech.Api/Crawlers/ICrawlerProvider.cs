using EstagioTech.Api.Models;

namespace EstagioTech.Api.Crawlers;

public interface ICrawlerProvider
{
    string SourceName { get; }
    Task<List<Job>> CrawlAsync();
}
