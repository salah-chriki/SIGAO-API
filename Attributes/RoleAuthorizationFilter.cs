using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Security.Claims;
using sigao.api.Logging;

namespace sigao.api.Attributes
{
    /// <summary>
    /// Authorization filter that handles role-based access control with detailed error responses
    /// </summary>
    public class RoleAuthorizationFilter : IAuthorizationFilter
    {
        private readonly string[] _requiredRoles;
        private readonly ILogger<RoleAuthorizationFilter> _logger;

        public RoleAuthorizationFilter(string[] requiredRoles, ILogger<RoleAuthorizationFilter> logger)
        {
            _requiredRoles = requiredRoles ?? throw new ArgumentNullException(nameof(requiredRoles));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var user = context.HttpContext.User;
            var userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userRole = user.FindFirst(ClaimTypes.Role)?.Value;
            var userEmail = user.FindFirst(ClaimTypes.Email)?.Value;

            // Check if user is authenticated
            if (!user.Identity?.IsAuthenticated ?? true)
            {
                _logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.AccessDenied,
                    "Unauthenticated access attempt to {Action} from IP {ClientIp}",
                    context.ActionDescriptor.DisplayName,
                    context.HttpContext.Connection.RemoteIpAddress?.ToString());

                context.Result = new UnauthorizedObjectResult(new
                {
                    error = new
                    {
                        code = "UNAUTHORIZED",
                        message = "Authentication required to access this resource"
                    }
                });
                return;
            }

            // Check if user has a role claim
            if (string.IsNullOrEmpty(userRole))
            {
                _logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.AccessDenied, "User {UserId} ({Email}) attempted to access {Action} but has no role claim",
                    userId, userEmail, context.ActionDescriptor.DisplayName);

                context.Result = new ObjectResult(new
                {
                    error = new
                    {
                        code = "INVALID_USER_ROLE",
                        message = "User role information is missing or invalid"
                    }
                })
                {
                    StatusCode = 403
                };
                return;
            }

            // Check if user has any of the required roles
            if (!_requiredRoles.Contains(userRole, StringComparer.Ordinal))
            {
                _logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.AccessDenied, "User {UserId} ({Email}) with role {Role} attempted to access {Action} requiring roles: {RequiredRoles}",
                    userId, userEmail, userRole, context.ActionDescriptor.DisplayName, string.Join(", ", _requiredRoles));

                context.Result = new ObjectResult(new
                {
                    error = new
                    {
                        code = "INSUFFICIENT_PERMISSIONS",
                        message = $"Access denied. Required role(s): {string.Join(", ", _requiredRoles)}",
                        details = new
                        {
                            userRole = userRole,
                            requiredRoles = _requiredRoles
                        }
                    }
                })
                {
                    StatusCode = 403
                };
                return;
            }

            // Log successful authorization
            _logger.LogDebug("User {UserId} ({Email}) with role {Role} successfully authorized for {Action}",
                userId, userEmail, userRole, context.ActionDescriptor.DisplayName);
        }
    }
}
