using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Services;
using sigao.api.Utilities;

namespace sigao.api.Controllers
{
    /// <summary>
    /// The alert centre: what needs the caller's attention now, computed from the dossiers in their scope
    /// (Utilities/AlertRules). Read-only; an alert goes away when the dossier moves on.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AlertsController(IAlertService alerts, IProjectService projects, ILogger<AlertsController> logger) : ControllerBase
    {
        // The header button and the dashboard digest show a handful of alerts and the count of all of them
        // (?top=6): the whole list reached 4.5 MB for an Admin of 5,000 dossiers, downloaded on every page.
        private const int MaxTop = 50;

        // GET /api/alerts[?projectId=…][&top=N]
        [HttpGet]
        public async Task<IActionResult> GetMine([FromQuery] string? projectId, [FromQuery] int? top)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();
            try
            {
                if (!string.IsNullOrWhiteSpace(projectId))
                {
                    if (await this.DenyUnlessInScopeAsync(projects, projectId) is { } denied) return denied;
                    projectId = await projects.ResolveProjectIdAsync(projectId);
                }
                var response = await alerts.GetForUserAsync(userId, User.FindFirst(ClaimTypes.Role)?.Value,
                    string.IsNullOrWhiteSpace(projectId) ? null : projectId);
                return Ok(WithCounts(response, top));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error computing alerts");
                return StatusCode(500, "Internal server error");
            }
        }

        // A new response: the one given may be AlertCache's shared instance, never changed in place. The order is the
        // service's (most urgent first), so the first N are the ones the header shows.
        private static AlertsResponse WithCounts(AlertsResponse response, int? top)
        {
            var visible = response.Alerts.Where(a => a.Severity != "info").ToList();
            return new AlertsResponse
            {
                GeneratedAt = response.GeneratedAt,
                Alerts = top is > 0 ? visible.Take(Math.Min(top.Value, MaxTop)).ToList() : response.Alerts,
                Total = visible.Count,
                CriticalCount = visible.Count(a => a.Severity == "critical"),
            };
        }
    }
}
