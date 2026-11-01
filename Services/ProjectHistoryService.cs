using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Mappers;
using Serilog;

namespace sigao.api.Services
{
    public interface IProjectHistoryService
    {
        Task UpdateProjectHistory(ProjectDto projectDto);
        void AuthorNewEntries(ProjectDto projectDto, IEnumerable<ProjectHistory> existing, string? currentUserId);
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

        // A decision dated more than this many days after the server's today is refused (time-zone slack only)
        public const int FutureToleranceDays = 1;

        /// <summary>
        /// Server-authors the history entries a client sends with a write (audit R16): the actor is the signed-in
        /// user and the record time is the server clock, whatever the client sent. The "date de l'action" may be
        /// chosen by the user but not in the future, nor before the dossier's latest recorded action.
        /// Entries echoing rows that already exist (same Id) are left alone. Throws ArgumentException (→ 400).
        /// </summary>
        public void AuthorNewEntries(ProjectDto projectDto, IEnumerable<ProjectHistory> existing, string? currentUserId)
        {
            if (projectDto.History == null) return;
            var existingRows = existing.ToList();
            var existingIds = existingRows.Select(h => h.Id).ToHashSet();
            DateTime? latest = existingRows.Count > 0 ? existingRows.Max(h => h.ActionDate) : null;
            var now = DateTime.UtcNow;

            foreach (var entry in projectDto.History.Where(h => string.IsNullOrEmpty(h.Id) || !existingIds.Contains(h.Id)))
            {
                entry.UserId = currentUserId ?? string.Empty;
                entry.Timestamp = now;
                if (entry.ActionDate == default) entry.ActionDate = now;
                ValidateActionDate(entry.ActionDate, latest);
            }
        }

        public static void ValidateActionDate(DateTime actionDate, DateTime? latestRecorded)
        {
            if (actionDate.Date > DateTime.Now.Date.AddDays(FutureToleranceDays))
                throw new ArgumentException($"La date de l'action ({actionDate:dd/MM/yyyy}) ne peut pas être dans le futur.");
            if (latestRecorded.HasValue && latestRecorded.Value != default && actionDate.Date < latestRecorded.Value.Date)
                throw new ArgumentException($"La date de l'action ({actionDate:dd/MM/yyyy}) est antérieure à la dernière action enregistrée sur ce dossier ({latestRecorded.Value:dd/MM/yyyy}).");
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