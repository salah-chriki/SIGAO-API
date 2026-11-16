using Microsoft.EntityFrameworkCore;
using sigao.api.Data;
using sigao.api.Interfaces;
using sigao.api.Models;
using sigao.api.Utilities;

namespace sigao.api.Services
{
    /// <summary>
    /// Workflow notifications, created by the server after a saved change instead of by the acting browser (which
    /// sent a second request after the save: lost if it failed or the tab closed, and free text to any role).
    /// Rule: whoever now has a step to take that they didn't have before the change is told, with the task inbox's
    /// wording (DaoFollowUp.PendingActions = task-inbox.ts rulesFor). The recipients are the active users of that role
    /// with access to the dossier, never the person who acted. The initiator also hears when the tender is declared
    /// unsuccessful (no one has a step then).
    /// </summary>
    public interface IWorkflowNotifier
    {
        /// <summary>The steps pending on the dossier as stored now (call before applying a change).</summary>
        Task<WorkflowSnapshot?> CaptureAsync(string projectId);

        /// <summary>Notifies the new steps since <paramref name="before"/>. Never throws: a notification must not undo a saved change.</summary>
        Task NotifyAsync(string projectId, WorkflowSnapshot? before, string? actorId);
    }

    public sealed record WorkflowSnapshot(string Stage, IReadOnlyList<DaoFollowUp.PendingAction> Actions);

    public class WorkflowNotifier(AppDbContext context, IProjectRepository projects, ILogger<WorkflowNotifier> logger,
        TimeProvider? clock = null) : IWorkflowNotifier
    {
        public async Task<WorkflowSnapshot?> CaptureAsync(string projectId)
        {
            var dao = await context.Daos.AsNoTracking().Where(d => d.ProjectId == projectId)
                .Select(d => new { d.Id, d.Stage }).FirstOrDefaultAsync();
            if (dao == null) return null;
            var markets = (await projects.GetMarketsByDaoAsync([dao.Id])).GetValueOrDefault(dao.Id);
            var hasRevisions = await context.Revisions.AsNoTracking()
                .AnyAsync(r => r.ReviewableType == ReviewableTypes.Dao && r.ReviewableId == dao.Id);
            // the SB's latest verdict, the same rule as the alert centre (AlertRules.SbReserve)
            var sbReserve = dao.Stage == "READY_FOR_PUBLICATION" && AlertRules.SbReserve(await context.ProjectHistories.AsNoTracking()
                .Where(h => h.ProjectId == projectId && (h.Action == "DAO_ESTIMATION_VALIDATED_SB" || h.Action == "DAO_ESTIMATION_REJECTED_SB"))
                .Select(h => new DTOs.DashboardHistoryDto { Timestamp = h.Timestamp, Action = h.Action, Stage = h.Stage, ActionDate = h.ActionDate })
                .ToListAsync());
            return new WorkflowSnapshot(dao.Stage, DaoFollowUp.PendingActions(dao.Stage, markets, hasRevisions, sbReserve));
        }

        public async Task NotifyAsync(string projectId, WorkflowSnapshot? before, string? actorId)
        {
            try
            {
                var after = await CaptureAsync(projectId);
                if (after == null) return;
                var title = await context.Daos.AsNoTracking().Where(d => d.ProjectId == projectId).Select(d => d.Title).FirstOrDefaultAsync() ?? "";

                var messages = new List<(string Role, string Message)>();
                foreach (var action in after.Actions)
                {
                    // drafts are the initiator's own business; an unchanged step was already announced
                    if (action.Kind == "draft") continue;
                    if (before != null && before.Actions.Any(a => a.Role == action.Role && a.Action == action.Action)) continue;
                    var note = string.IsNullOrEmpty(action.Note) ? "" : $" ({action.Note})";
                    // the CE sent it back: the SM's step is the same as on a first submission, say why it is back
                    var what = before?.Stage == "VALIDATION_CE" && after.Stage == "VALIDATION_SM"
                        ? NotificationTurns.CeRemarksStep
                        : action.Action;
                    messages.Add((action.Role, $"{NotificationTurns.Prefix} : {what}{note} — « {title} »."));
                }

                var recipients = new List<Notification>();
                if (messages.Count > 0)
                {
                    var roles = messages.Select(m => m.Role).Distinct().ToList();
                    var users = (await UsersWithAccessAsync(projectId)).Where(u => roles.Contains(u.Role) && u.Id != actorId).ToList();
                    foreach (var (role, message) in messages)
                        recipients.AddRange(users.Where(u => u.Role == role).Select(u => New(u.Id, actorId, projectId, message)));
                }

                if (after.Stage == "CLOSED" && before?.Stage == "AWARDING")
                {
                    var initiator = await context.Projects.AsNoTracking().Where(p => p.Id == projectId).Select(p => p.InitiatorId).FirstOrDefaultAsync();
                    if (!string.IsNullOrEmpty(initiator) && initiator != actorId)
                        recipients.Add(New(initiator, actorId, projectId, $"L’appel d’offres « {title} » a été déclaré infructueux : le dossier est clôturé."));
                }

                if (recipients.Count == 0) return;
                context.Notifications.AddRange(recipients);
                await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Could not create workflow notifications for project {ProjectId}", projectId);
            }
        }

        // stamped by the same clock as the history it is compared with (NotificationDto.ProjectChangedSince)
        private Notification New(string userId, string? actorId, string projectId, string message)
        {
            var now = (clock ?? TimeProvider.System).GetUtcNow().UtcDateTime;
            return new()
            {
                CreatedAt = now,
                UpdatedAt = now,
                UserId = userId,
                ActorId = string.IsNullOrEmpty(actorId) ? null : actorId,
                ProjectId = projectId,
                Message = message,
                IsRead = false,
            };
        }

        // Same scope rule as UserRepository.GetUsersWithAccessToProjectAsync, active accounts only
        private async Task<List<(string Id, string Role)>> UsersWithAccessAsync(string projectId)
        {
            var project = await context.Projects.AsNoTracking().Where(p => p.Id == projectId)
                .Select(p => new { p.DirectionId, p.DivisionId }).FirstOrDefaultAsync();
            if (project == null) return [];
            var ids = context.UserProjectAccess.AsNoTracking()
                .Where(a => a.DirectionId == project.DirectionId && (a.DivisionId == project.DivisionId || a.DivisionId == null))
                .Select(a => a.UserId);
            var users = await context.Users.AsNoTracking().Where(u => u.IsActive && ids.Contains(u.Id))
                .Select(u => new { u.Id, u.Role }).ToListAsync();
            return users.Select(u => (u.Id, u.Role)).Distinct().ToList();
        }
    }
}
