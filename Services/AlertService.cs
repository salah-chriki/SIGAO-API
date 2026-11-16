using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using sigao.api.Data;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Models;
using sigao.api.Utilities;

namespace sigao.api.Services
{
    public interface IAlertService
    {
        /// <summary>The alerts of the dossiers in the user's scope that this role sees (AlertRules.ForViewer), most
        /// urgent first. `projectId`: only that dossier's.</summary>
        Task<AlertsResponse> GetForUserAsync(string userId, string? role, string? projectId = null);
    }

    /// <summary>
    /// Computes the alert centre on request from the dossiers' current state: nothing is stored, so an alert can't go
    /// stale or be forgotten when the dossier moves. Reads the role dashboards' slim list (same scope as every project
    /// endpoint) plus a few column projections: market milestone dates, market budgets, the DAO's document categories,
    /// the viewer's readings and, for supervision, who can act where.
    /// </summary>
    public class AlertService(AppDbContext context, IProjectRepository projects, IOptions<DocumentManagementOptions> documentOptions,
        AlertCache cache, IDossierHoldService? holds = null, TimeProvider? clock = null) : IAlertService
    {
        // Past this many projects every row is read rather than sending a huge IN list (SQL Server caps a query at
        // 2,100 parameters), as ProjectRepository.GetMarketsByDaoAsync does
        private const int MaxIdFilter = 500;

        // The DAO stages at which the rules read market milestones / documents (AlertRules.ForProject)
        private static readonly string[] MilestoneStages = ["TENDERING", "AWARDING", "CONTRACTING"];
        private static readonly string[] DocumentStages =
            ["ELABORATION", "VALIDATION_SM", "VALIDATION_CE", "VALIDATION_ESTIMATION_SB", "READY_FOR_PUBLICATION", "CONTRACTING"];

        private static readonly string[] SeesEveryDossier = ["Admin", "FunctionalAdmin"];
        private static readonly string[] SeesNoActor = ["Admin", "Consultant", "FunctionalAdmin"];
        // the roles a dossier needs an actor for (no actor → alert)
        private static readonly string[] ActorRoles = ["ST", "SM", "CE", "SB"];

        // The whole list is cached briefly (AlertCache: 30 s, dropped by any write). Viewers who see every dossier share an
        // entry per role: their list depends on nothing else. One dossier's alerts (?projectId=, the dossier page right
        // after an action) are cheap and always computed.
        public Task<AlertsResponse> GetForUserAsync(string userId, string? role, string? projectId = null)
        {
            if (projectId != null || role is null or "SOR" or "TP")
                return ComputeAsync(userId, role, projectId);
            var key = SeesEveryDossier.Contains(role) ? $"{role}|*" : $"{role}|{userId}";
            return cache.GetOrComputeAsync(key, () => ComputeAsync(userId, role, null));
        }

        private async Task<AlertsResponse> ComputeAsync(string userId, string? role, string? projectId)
        {
            var now = (clock ?? TimeProvider.System).GetUtcNow().UtcDateTime;
            var response = new AlertsResponse { GeneratedAt = now };
            if (role is null or "SOR" or "TP") return response;

            var list = (await projects.GetDashboardProjectsAsync(SeesEveryDossier.Contains(role) ? null : userId, projectId))
                .Where(p => !AlertRules.OutOfWorkflowStages.Contains(p.Stage))
                .ToList();
            if (list.Count == 0) return response;

            var ids = list.Select(p => p.Id).ToList();
            var byId = ids.Count <= MaxIdFilter;
            // Past MaxIdFilter, the side queries are narrowed by the DAO stage at which the rules read them (a join,
            // not an IN list) instead of reading every row in the database
            var scheduleStages = MilestoneStages;
            var documentStages = DocumentStages;
            // ...and, for a viewer with a scope, by that scope (a sub-select): without it an SB with 689 dossiers read
            // the milestones and documents of every DAO at those stages, ~3,400 (perf/round-4)
            var scope = !byId && !SeesEveryDossier.Contains(role)
                ? await projects.GetAccessibleProjectIdsQueryAsync(userId)
                : null;

            // Market milestones, newest first (the history order the web reads)
            var events = context.ProjectHistories.AsNoTracking()
                .Where(h => h.ProjectId != null && h.MarketId != null && AlertRules.MarketMilestoneActions.Contains(h.Action));
            events = byId
                ? events.Where(h => ids.Contains(h.ProjectId!))
                : events.Where(h => h.Project!.Dao != null && scheduleStages.Contains(h.Project.Dao.Stage));
            if (scope != null) events = events.Where(h => scope.Contains(h.ProjectId!));
            var eventsByProject = (await events
                    .Select(h => new { h.Id, h.ProjectId, h.MarketId, h.Action, h.ActionDate, h.Timestamp, h.CreatedAt })
                    .ToListAsync())
                .OrderByDescending(h => h.CreatedAt).ThenBy(h => h.Id, StringComparer.Ordinal)
                .GroupBy(h => h.ProjectId!)
                .ToDictionary(g => g.Key, g => (IReadOnlyList<AlertRules.MarketEvent>)g
                    .Select(h => new AlertRules.MarketEvent(h.MarketId!, h.Action, AlertRules.EventDay(h.ActionDate, h.Timestamp)))
                    .ToList());

            // Market budgets: awarded amount per lot, its estimate where nothing is awarded (decides the visa milestone)
            var lots = context.Lots.AsNoTracking().Where(l => l.MarketId != null);
            lots = byId
                ? lots.Where(l => ids.Contains(l.Dao!.ProjectId))
                : lots.Where(l => scheduleStages.Contains(l.Dao!.Stage));
            if (scope != null) lots = lots.Where(l => scope.Contains(l.Dao!.ProjectId));
            var budgets = (await lots
                    .Select(l => new
                    {
                        l.MarketId,
                        l.EstimatedBudget,
                        Awarded = l.Bids.Where(b => b.Id == l.AwardedBidId).Select(b => (decimal?)b.Amount).FirstOrDefault(),
                    })
                    .ToListAsync())
                .GroupBy(l => l.MarketId!)
                .ToDictionary(g => g.Key, g => g.Sum(l => l.Awarded is > 0 ? l.Awarded.Value : l.EstimatedBudget));

            // Documents of the DAOs (dossier rules v2 only)
            var dossierRules = documentOptions.Value.DossierV2Enabled;
            var documentsByProject = new Dictionary<string, List<(string Id, string Name, DocumentCategory Category, int Version, string? UploadedBy)>>();
            if (dossierRules)
            {
                var documents = context.Documents.AsNoTracking().Where(d => d.DocumentableType == nameof(Dao));
                documents = byId
                    ? documents.Where(d => ids.Contains(d.DocumentableId))
                    : documents.Where(d => context.Daos.Any(dao => dao.ProjectId == d.DocumentableId && documentStages.Contains(dao.Stage)));
                if (scope != null) documents = documents.Where(d => scope.Contains(d.DocumentableId));
                documentsByProject = (await documents
                        .Select(d => new { d.Id, d.Name, d.Category, d.FileVersion, d.UploadedBy, d.DocumentableId })
                        .ToListAsync())
                    .GroupBy(d => d.DocumentableId)
                    .ToDictionary(g => g.Key, g => g.Select(d => (d.Id, d.Name, d.Category, d.FileVersion, d.UploadedBy)).ToList());
            }

            // The viewer's readings, for their own reading gate
            var readings = new HashSet<(string DocumentId, int Version, string Stage)>();
            if (dossierRules && role is "SM" or "CE" or "SB")
            {
                var readingStages = AlertRules.ReadingStages;
                readings = (await context.DocumentConsultations.AsNoTracking()
                        .Where(c => c.UserId == userId && readingStages.Contains(c.Stage))
                        .Select(c => new { c.DocumentId, c.FileVersion, c.Stage })
                        .ToListAsync())
                    .Select(c => (c.DocumentId, c.FileVersion, c.Stage))
                    .ToHashSet();
            }

            // Who can act where (supervision only): active accounts and their direction / division accesses
            var access = SeesNoActor.Contains(role)
                ? await context.UserProjectAccess.AsNoTracking()
                    .Where(a => a.User != null && a.User.IsActive)
                    .Select(a => new { a.User!.Role, a.DirectionId, a.DivisionId })
                    .ToListAsync()
                : null;

            // (role, direction) of direction-wide accesses and (role, division) of division accesses: one lookup per
            // dossier and role instead of a scan of every access row (5,000 dossiers × 4 roles × 400 rows for Admin)
            var directionActors = access?.Where(a => a.DivisionId == null).Select(a => (a.Role, a.DirectionId)).ToHashSet();
            var divisionActors = access?.Where(a => a.DivisionId != null).Select(a => (a.Role, (string?)a.DivisionId)).ToHashSet();

            // who holds each dossier and since when: the wait alerts follow it (working days, stage thresholds)
            var followUps = holds == null ? null : await holds.ComputeAsync([.. list.Select(p =>
                new HoldSubject(p.Id, p.Stage, p.Dao.EstimatedBudget, p.Dao.Revisions.Count > 0, p.Markets))]);

            var today = AlertRules.Today(now);
            var alerts = new List<AlertDto>();
            foreach (var project in list)
            {
                var documents = documentsByProject.GetValueOrDefault(project.Id);
                var projectAlerts = new List<AlertDto>();
                var input = new AlertRules.Input
                {
                    Project = project,
                    Documents = dossierRules ? (documents ?? []).Select(d => d.Category).ToHashSet() : null,
                    MarketEvents = eventsByProject.GetValueOrDefault(project.Id) ?? [],
                    MarketBudgets = budgets,
                    FollowUp = followUps?.GetValueOrDefault(project.Id),
                    RolesWithoutActor = access == null ? null : ActorRoles.Where(r => !directionActors!.Contains((r, project.DirectionId))
                            && !divisionActors!.Contains((r, project.DivisionId)))
                        .ToList(),
                };
                projectAlerts.AddRange(AlertRules.ForProject(input, today));

                // DossierService.EnsureStageChangeAllowedAsync's reading rule, for the validator whose turn it is
                if (dossierRules && AlertRules.ReadingStages.Contains(project.Stage)
                    && DaoFollowUp.RolesWaitedOn(project.Stage, project.Markets).Contains(role))
                {
                    var unread = (documents ?? [])
                        .Where(d => DossierPolicy.RequiredToRead.Contains(d.Category) && d.UploadedBy != userId
                            && !readings.Contains((d.Id, d.Version, project.Stage)))
                        .Select(d => d.Name)
                        // the documents query has no order: sorted so the message doesn't depend on the query plan
                        .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                        .ToList();
                    AlertRules.AddDocumentsToRead(projectAlerts, project, role, unread);
                }
                alerts.AddRange(projectAlerts);
            }

            response.Alerts = AlertRules.ForViewer(alerts, role);
            return response;
        }
    }
}
