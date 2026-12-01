using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Security.Claims;

namespace sigao.api.Attributes
{
    /// <summary>
    /// Authorization attribute that requires the user to have one of the specified roles
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public class RequireRoleAttribute : Attribute, IAuthorizationFilter
    {
        /// <summary>
        /// Initializes a new instance of the RequireRoleAttribute
        /// </summary>
        /// <param name="roles">The roles required to access the resource</param>
        public RequireRoleAttribute(params string[] roles)
        {
            RequiredRoles = roles ?? throw new ArgumentNullException(nameof(roles));

            if (roles.Length == 0)
                throw new ArgumentException("At least one role must be specified", nameof(roles));
        }

        /// <summary>
        /// Gets the required roles
        /// </summary>
        public string[] RequiredRoles { get; }

        /// <summary>
        /// Performs authorization check
        /// </summary>
        /// <param name="context">The authorization filter context</param>
        public void OnAuthorization(AuthorizationFilterContext context)
        {
            // Check if user is authenticated
            if (!context.HttpContext.User.Identity?.IsAuthenticated ?? true)
            {
                context.Result = new UnauthorizedObjectResult(new
                {
                    error = new
                    {
                        code = "UNAUTHORIZED",
                        message = "Authentication required"
                    }
                });
                return;
            }

            // Get user's role from claims
            var userRole = context.HttpContext.User.FindFirst(ClaimTypes.Role)?.Value;

            if (string.IsNullOrEmpty(userRole))
            {
                context.Result = new ForbidResult();
                return;
            }

            // Check if user has any of the required roles
            // Exact match, like every other role check in the API ("Admin" ==): a case-insensitive match let an
            // account stored as "admin" pass here while ProjectScope treated it as a scoped user
            if (!RequiredRoles.Contains(userRole, StringComparer.Ordinal))
            {
                context.Result = new ObjectResult(new
                {
                    error = new
                    {
                        code = "INSUFFICIENT_PERMISSIONS",
                        message = $"Access denied. Required role(s): {string.Join(", ", RequiredRoles)}. Current role: {userRole}"
                    }
                })
                {
                    StatusCode = 403
                };
                return;
            }

            // User has required role, allow access
        }
    }
}
