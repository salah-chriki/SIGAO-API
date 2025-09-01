using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Mappers;
using sigao.api.Models;
using Serilog;

namespace sigao.api.Core.Services
{
    public interface IProjectHistoryService
    {
        Task AddProjectHistory(ProjectDto projectDto);
        Task<IEnumerable<ProjectHistory>> GetRecentHistory(int limit);
    }

    public class ProjectHistoryService : IProjectHistoryService
    {
        private readonly IProjectHistoryRepository _historyRepository;
        private readonly ILogger<ProjectHistoryService> _logger;

        public ProjectHistoryService(
            IProjectHistoryRepository historyRepository,
            ILogger<ProjectHistoryService> logger)
        {
            _historyRepository = historyRepository;
            _logger = logger;
        }

        public async Task AddProjectHistory(ProjectDto projectDto)
        {
            // Don't process existing history entries from the DTO - they're already in the database
            // Instead, create a single new history entry for this update operation
            try
            {
                var newHistoryEntry = new ProjectHistory
                {
                    Id = $"hist-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
                    ProjectId = projectDto.Id,
                    Action = "Project Updated",
                    Stage = projectDto.Stage,
                    Details = $"Project properties updated at {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}",
                    Timestamp = DateTime.UtcNow,
                    ActionDate = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    UserId = null // System operation - no specific user
                };

                await _historyRepository.AddAsync(newHistoryEntry);
                _logger.LogInformation("Successfully added history entry {HistoryId} for project {ProjectId}", 
                    newHistoryEntry.Id, projectDto.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create new history entry for project {ProjectId}", projectDto.Id);
                // Don't throw - history logging should not break the main project update operation
            }
        }

        public async Task<IEnumerable<ProjectHistory>> GetRecentHistory(int limit)
        {
            return await _historyRepository.GetRecentHistory(limit);
        }
    }
}
