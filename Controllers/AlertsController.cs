using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
        // GET /api/alerts[?projectId=…]
        [HttpGet]
        public async Task<IActionResult> GetMine([FromQuery] string? projectId)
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
                return Ok(await alerts.GetForUserAsync(userId, User.FindFirst(ClaimTypes.Role)?.Value,
                    string.IsNullOrWhiteSpace(projectId) ? null : projectId));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error computing alerts");
                return StatusCode(500, "Internal server error");
            }
        }
    }
}
