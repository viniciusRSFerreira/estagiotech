namespace EstagioTech.Api.DTOs;

public class JobResponseDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Company { get; set; } = string.Empty;
    public string Logo { get; set; } = string.Empty;
    public string LogoColor { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string Mode { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public decimal Salary { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public DateTime PublishedAt { get; set; }
    public bool Featured { get; set; }
    public List<string> Stack { get; set; } = [];
    public List<string> Requirements { get; set; } = [];
}
