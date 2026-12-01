using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Security.Claims;

namespace sigao.api.Attributes
{
    /// <summary>
    /// Authorization attribute that requires the user to have one of the specified permissions.
    /// Admin role bypasses all permission checks.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public class RequirePermissionAttribute : Attribute, IAuthorizationFilter
    {
        /// <summary>
        /// Initializes a new instance of the RequirePermissionAttribute.
        /// User must have at least one of the specified permissions.
        /// </summary>
        /// <param name="permissions">The permissions required to access the resource (OR logic)</param>
        public RequirePermissionAttribute(params string[] permissions)
        {
            RequiredPermissions = permissions ?? throw new ArgumentNullException(nameof(permissions));

            if (permissions.Length == 0)
                throw new ArgumentException("At least one permission must be specified", nameof(permissions));
        }

        /// <summary>
        /// Gets the required permissions
        /// </summary>
        public string[] RequiredPermissions { get; }

        /// <summary>
        /// Performs authorization check
        /// </summary>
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

            // Get user's role - Admin bypasses all permission checks
            var userRole = context.HttpContext.User.FindFirst(ClaimTypes.Role)?.Value;
            if (userRole == "Admin")
            {
                return; // Admin has all permissions
            }

            // Get user's permissions from claims
            var userPermissions = context.HttpContext.User
                .FindAll("Permission")
                .Select(c => c.Value)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            // Check if user has any of the required permissions
            if (!RequiredPermissions.Any(userPermissions.Contains))
            {
                context.Result = new ObjectResult(new
                {
                    error = new
                    {
                        code = "INSUFFICIENT_PERMISSIONS",
                        message = $"Access denied. Required permission(s): {string.Join(", ", RequiredPermissions)}"
                    }
                })
                {
                    StatusCode = 403
                };
                return;
            }

            // User has required permission, allow access
        }
    }
}
