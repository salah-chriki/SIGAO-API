using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using sigao.api.Interfaces;

namespace sigao.api.Utilities
{
    /// <summary>
    /// The project scope every project endpoint applies (B15), for controllers whose resources hang off a project:
    /// Admin sees everything, anyone else only the projects their direction/division access rows cover.
    /// </summary>
    public static class ProjectScope
    {
        public static bool IsAdmin(this ClaimsPrincipal user) => user.FindFirst(ClaimTypes.Role)?.Value == "Admin";

        /// <summary>Null when unrestricted (Admin), otherwise the ids of the projects the caller may use.</summary>
        public static async Task<HashSet<string>?> AccessibleProjectIdsAsync(this ClaimsPrincipal user, IProjectService projects) =>
            user.IsAdmin() ? null : await projects.GetAccessibleProjectIdsAsync(user.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "");

        /// <summary>
        /// Null when the caller may use the project a project, DAO or market id belongs to; otherwise the answer to
        /// give: 403 when it exists outside their scope, 404 when it does not exist.
        /// </summary>
        public static async Task<IActionResult?> DenyUnlessInScopeAsync(this ControllerBase controller, IProjectService projects, string projectDaoOrMarketId)
        {
            var projectId = string.IsNullOrWhiteSpace(projectDaoOrMarketId) ? null : await projects.ResolveProjectIdAsync(projectDaoOrMarketId);
            if (projectId == null)
                return controller.NotFound(new { error = new { code = "NOT_FOUND", message = "Unknown project, DAO or market" } });
            var accessible = await controller.User.AccessibleProjectIdsAsync(projects);
            return accessible == null || accessible.Contains(projectId) ? null : controller.Forbid();
        }
    }
}
