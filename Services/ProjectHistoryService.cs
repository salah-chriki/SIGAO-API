using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Mappers;
using Serilog;

namespace sigao.api.Services
{
    public interface IProjectHistoryService
    {
        Task UpdateProjectHistory(ProjectDto projectDto);
        Task<IEnumerable<ProjectHistory>> GetRecentHistory(int limit);
        Task<int> DeleteHistoryForStage(string projectId, string stage);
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

        public async Task UpdateProjectHistory(ProjectDto projectDto)
        {
            if (projectDto.History == null || !projectDto.History.Any())
            {
                _logger.LogInformation("No history entries to update for project {ProjectId}", projectDto.Id);
                return;
            }

            foreach (var historyDto in projectDto.History)
            {
                try
                {
                    // Replace AUTO_GENERATE in Action with the DAO reference
                    if (historyDto.Action.Contains("AUTO_GENERATE"))
                    {
                        historyDto.Action = historyDto.Action.Replace("AUTO_GENERATE", projectDto.Dao?.Reference ?? string.Empty);
                    }
                    
                    var model = ProjectHistoryMapper.ToModel(historyDto);
                    model.ProjectId = projectDto.Id;
                    await _historyRepository.AddAsync(model);
                    Log.Information("Successfully added history entry {HistoryId} for project {ProjectId}", 
                        historyDto.Id, projectDto.Id);
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Failed to save history ID {HistoryId} for project {ProjectId}", 
                        historyDto.Id, projectDto.Id);
                }
            }
        }

        public async Task<IEnumerable<ProjectHistory>> GetRecentHistory(int limit)
        {
            return await _historyRepository.GetRecentHistory(limit);
        }

        public async Task<int> DeleteHistoryForStage(string projectId, string stage)
        {
            var deleted = await _historyRepository.DeleteByProjectAndStageAsync(projectId, stage);
            _logger.LogInformation("Deleted {Count} history entries for project {ProjectId} at stage {Stage}",
                deleted, projectId, stage);
            return deleted;
        }
    }
}