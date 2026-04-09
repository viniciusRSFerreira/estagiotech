using EstagioTech.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace EstagioTech.Api.Controllers;

[ApiController]
[Route("api/crawler")]
public class CrawlerController : ControllerBase
{
    private readonly ICrawlerService _crawlerService;

    public CrawlerController(ICrawlerService crawlerService)
    {
        _crawlerService = crawlerService;
    }

    [HttpPost("run")]
    public async Task<IActionResult> Run()
    {
        var newJobs = await _crawlerService.RunAsync();
        return Ok(new { newJobs });
    }
}