namespace EstagioTech.Api.Services.Interfaces;

public interface ICrawlerService
{
    Task<int> RunAsync();
}