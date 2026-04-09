using EstagioTech.Api.Data;
using EstagioTech.Api.DTOs;
using EstagioTech.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EstagioTech.Api.Services;

public class JobService : IJobService
{
    private readonly AppDbContext _context;

    public JobService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<JobResponseDto>> GetAllAsync()
    {
        return await _context.Jobs
            .OrderByDescending(job => job.PublishedAt)
            .Select(job => new JobResponseDto
            {
                Id = job.Id,
                Title = job.Title,
                Company = job.Company,
                Logo = job.Logo,
                LogoColor = job.LogoColor,
                Area = job.Area,
                Mode = job.Mode,
                State = job.State,
                City = job.City,
                Salary = job.Salary,
                Description = job.Description,
                Source = job.Source,
                Url = job.Url,
                PublishedAt = job.PublishedAt,
                Featured = job.Featured,
                Stack = job.Stack,
                Requirements = job.Requirements
            })
            .ToListAsync();
    }

    public async Task<JobResponseDto?> GetByIdAsync(int id)
    {
        return await _context.Jobs
            .Where(job => job.Id == id)
            .Select(job => new JobResponseDto
            {
                Id = job.Id,
                Title = job.Title,
                Company = job.Company,
                Logo = job.Logo,
                LogoColor = job.LogoColor,
                Area = job.Area,
                Mode = job.Mode,
                State = job.State,
                City = job.City,
                Salary = job.Salary,
                Description = job.Description,
                Source = job.Source,
                Url = job.Url,
                PublishedAt = job.PublishedAt,
                Featured = job.Featured,
                Stack = job.Stack,
                Requirements = job.Requirements
            })
            .FirstOrDefaultAsync();
    }
}
