using EstagioTech.Api.DTOs;

namespace EstagioTech.Api.Services.Interfaces;

public interface IJobService
{
    Task<List<JobResponseDto>> GetAllAsync();
    Task<JobResponseDto?> GetByIdAsync(int id);
}
