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
    public class AlertService(AppDbContext context, IProjectRepository projects, IOptions<DocumentManagementOptions> documentOptions) : IAlertService
    {
        // Past this many projects every row is read rather than sending a huge IN list (SQL Server caps a query at
        // 2,100 parameters), as ProjectRepository.GetMarketsByDaoAsync does
        private const int MaxIdFilter = 500;

        // The DAO stages at which the rules read market milestones / documents (AlertRules.ForProject)
        private static readonly string[] MilestoneStages = { "TENDERING", "AWARDING", "CONTRACTING" };
        private static readonly string[] DocumentStages =
            { "ELABORATION", "VALIDATION_SM", "VALIDATION_CE", "VALIDATION_ESTIMATION_SB", "READY_FOR_PUBLICATION", "CONTRACTING" };

        private static readonly string[] SeesEveryDossier = { "Admin", "FunctionalAdmin" };
        private static readonly string[] SeesNoActor = { "Admin", "Consultant", "FunctionalAdmin" };

        public async Task<AlertsResponse> GetForUserAsync(string userId, string? role, string? projectId = null)
        {
            var now = DateTime.UtcNow;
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

            // Market milestones, newest first (the history order the web reads)
            var events = context.ProjectHistories.AsNoTracking()
                .Where(h => h.ProjectId != null && h.MarketId != null && AlertRules.MarketMilestoneActions.Contains(h.Action));
            events = byId
                ? events.Where(h => ids.Contains(h.ProjectId!))
                : events.Where(h => h.Project!.Dao != null && scheduleStages.Contains(h.Project.Dao.Stage));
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

            var today = AlertRules.Today(now);
            var alerts = new List<AlertDto>();
            foreach (var project in list)
            {
                var documents = documentsByProject.GetValueOrDefault(project.Id);
                var projectAlerts = new List<AlertDto>();
                var input = new AlertRules.Input
                {
                    Project = project,
                    Documents = dossierRules ? (documents ?? new()).Select(d => d.Category).ToHashSet() : null,
                    MarketEvents = eventsByProject.GetValueOrDefault(project.Id) ?? Array.Empty<AlertRules.MarketEvent>(),
                    MarketBudgets = budgets,
                    RolesWithoutActor = access == null ? null : new[] { "ST", "SM", "CE", "SB" }
                        .Where(r => !access.Any(a => a.Role == r && (a.DivisionId == null
                            ? a.DirectionId == project.DirectionId
                            : a.DivisionId == project.DivisionId)))
                        .ToList(),
                };
                projectAlerts.AddRange(AlertRules.ForProject(input, today));

                // DossierService.EnsureStageChangeAllowedAsync's reading rule, for the validator whose turn it is
                if (dossierRules && AlertRules.ReadingStages.Contains(project.Stage)
                    && DaoFollowUp.RolesWaitedOn(project.Stage, project.Markets).Contains(role))
                {
                    var unread = (documents ?? new())
                        .Where(d => DossierPolicy.RequiredToRead.Contains(d.Category) && d.UploadedBy != userId
                            && !readings.Contains((d.Id, d.Version, project.Stage)))
                        .Select(d => d.Name)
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
