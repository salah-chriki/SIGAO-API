using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Mappers;

namespace sigao.api.Services
{
    public interface IProjectHistoryService
    {
        Task<List<ProjectHistory>> UpdateProjectHistory(ProjectDto projectDto, IReadOnlySet<string> existingIds);
        void AuthorNewEntries(ProjectDto projectDto, IEnumerable<ProjectHistory> existing, string? currentUserId, string? currentRole = null);
        Task<IEnumerable<ProjectHistory>> GetRecentHistory(int limit);
        Task<int> DeleteHistoryForStage(string projectId, string stage);
    }

    public class ProjectHistoryService : IProjectHistoryService
    {
        private readonly IProjectHistoryRepository _historyRepository;
        private readonly ILogger<ProjectHistoryService> _logger;
        private readonly TimeProvider _clock;

        public ProjectHistoryService(
            IProjectHistoryRepository historyRepository,
            ILogger<ProjectHistoryService> logger,
            TimeProvider? clock = null)
        {
            _historyRepository = historyRepository;
            _logger = logger;
            _clock = clock ?? TimeProvider.System;
        }

        // A decision dated more than this many days after the server's today is refused (time-zone slack only)
        public const int FutureToleranceDays = 1;

        /// <summary>
        /// Server-authors the history entries a client sends with a write (audit R16): the actor is the signed-in
        /// user and the record time is the server clock, whatever the client sent. The "date de l'action" may be
        /// chosen by the user but not in the future, nor before the dossier's latest recorded action.
        /// Entries echoing rows that already exist (same Id) are left alone. Throws ArgumentException (→ 400).
        /// </summary>
        public void AuthorNewEntries(ProjectDto projectDto, IEnumerable<ProjectHistory> existing, string? currentUserId, string? currentRole = null)
        {
            if (projectDto.History == null) return;
            var existingRows = existing.ToList();
            var existingIds = existingRows.Select(h => h.Id).ToHashSet();
            DateTime? latest = existingRows.Count > 0 ? existingRows.Max(h => h.ActionDate) : null;
            var now = _clock.GetUtcNow().UtcDateTime;
            var localToday = _clock.GetLocalNow().Date;

            foreach (var entry in projectDto.History.Where(h => string.IsNullOrEmpty(h.Id) || !existingIds.Contains(h.Id)))
            {
                entry.UserId = currentUserId ?? string.Empty;
                // the author's role at the time, never the client's word (a later role change does not rewrite it)
                entry.Role = currentRole ?? string.Empty;
                entry.Timestamp = now;
                if (entry.ActionDate == default) entry.ActionDate = now;
                ValidateActionDate(entry.ActionDate, latest, localToday);
            }
        }

        // localToday: the server's local calendar day, read from the injected clock
        public static void ValidateActionDate(DateTime actionDate, DateTime? latestRecorded, DateTime localToday)
        {
            if (actionDate.Date > localToday.Date.AddDays(FutureToleranceDays))
                throw new ArgumentException($"La date de l'action ({actionDate:dd/MM/yyyy}) ne peut pas être dans le futur.");
            if (latestRecorded.HasValue && latestRecorded.Value != default && actionDate.Date < latestRecorded.Value.Date)
                throw new ArgumentException($"La date de l'action ({actionDate:dd/MM/yyyy}) est antérieure à la dernière action enregistrée sur ce dossier ({latestRecorded.Value:dd/MM/yyyy}).");
        }

        /// <summary>
        /// Records the entries a write adds to the dossier's history. Only new entries are written: a body that
        /// echoes the history it read (entries whose Id the dossier already has) used to store every one of them a
        /// second time under a new id. A failure is not swallowed any more: the caller's transaction rolls the whole
        /// write back, so a stage never changes without its history entry.
        /// </summary>
        public async Task<List<ProjectHistory>> UpdateProjectHistory(ProjectDto projectDto, IReadOnlySet<string> existingIds)
        {
            var added = (projectDto.History ?? [])
                .Where(h => string.IsNullOrEmpty(h.Id) || !existingIds.Contains(h.Id))
                .ToList();
            if (added.Count == 0)
            {
                _logger.LogDebug("No new history entries for project {ProjectId}", projectDto.Id);
                return [];
            }

            var models = new List<ProjectHistory>();
            foreach (var historyDto in added)
            {
                // Replace AUTO_GENERATE in Action with the DAO reference
                if (historyDto.Action.Contains("AUTO_GENERATE", StringComparison.Ordinal))
                {
                    historyDto.Action = historyDto.Action.Replace("AUTO_GENERATE", projectDto.Dao?.Reference ?? string.Empty, StringComparison.Ordinal);
                }

                var model = ProjectHistoryMapper.ToModel(historyDto);
                model.ProjectId = projectDto.Id;
                await _historyRepository.AddAsync(model);
                models.Add(model);
                _logger.LogInformation("Added history entry {Action} for project {ProjectId}", model.Action, projectDto.Id);
            }
            return models;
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
