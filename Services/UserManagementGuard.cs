using sigao.api.Logging;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using sigao.api.Data;
using sigao.api.Models;

namespace sigao.api.Services
{
    /// <summary>
    /// Who may manage accounts: Admin, and any active user holding the ManageUsers permission (by default the
    /// FunctionalAdmin role). The permission is read from the database on each request, so granting or revoking it
    /// takes effect at once (the JWT carries no permission claims). A manager who is not Admin cannot touch the
    /// accounts that manage others (Admin, FunctionalAdmin) nor hand out ManageUsers.
    /// </summary>
    public interface IUserManagementGuard
    {
        Task<bool> CanManageUsersAsync(ClaimsPrincipal caller);

        /// <summary>Null when the change is allowed, else the French reason it is refused (answered with 403).</summary>
        Task<string?> RefusalAsync(ClaimsPrincipal caller, string? targetUserId, string? newRole, IEnumerable<string>? permissions);

        /// <summary>Writes a user-management event to AuditLogs (category Security). Never throws.</summary>
        Task AuditAsync(string operation, string targetUserId, string? targetName, object? metadata = null);
    }

    public static class UserAuditOperations
    {
        public const string Create = "User.Create";
        public const string Update = "User.Update";
        public const string Delete = "User.Delete";
        public const string PasswordReset = "User.PasswordReset";
        public const string AccessChange = "User.AccessChange";
    }

    public class UserManagementGuard(AppDbContext context, IHttpContextAccessor httpContextAccessor, ILogger<UserManagementGuard> logger)
        : IUserManagementGuard
    {
        private static readonly string[] ManagerRoles = [UserRoles.Admin, UserRoles.FunctionalAdmin];

        // Case and spaces ignored: "admin" must be refused like "Admin" (it used to pass and then match
        // [RequireRole("Admin")]); an unknown role is refused by UserService with a 400
        private static bool IsManagerRole(string? role) => UserRoles.Canonical(role) is { } r && ManagerRoles.Contains(r);

        public async Task<bool> CanManageUsersAsync(ClaimsPrincipal caller)
        {
            if (caller.FindFirst(ClaimTypes.Role)?.Value == "Admin") return true;
            var id = caller.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(id)) return false;
            var user = await context.Users.AsNoTracking().Include(u => u.Permissions).FirstOrDefaultAsync(u => u.Id == id);
            return user is { IsActive: true }
                && Permissions.GetEffectivePermissions(user.Role, user.Permissions).Contains(Permissions.ManageUsers);
        }

        public async Task<string?> RefusalAsync(ClaimsPrincipal caller, string? targetUserId, string? newRole, IEnumerable<string>? permissions)
        {
            if (!await CanManageUsersAsync(caller)) return "Vous n'avez pas le droit de gérer les comptes utilisateurs.";
            if (caller.FindFirst(ClaimTypes.Role)?.Value == "Admin") return null;

            if (newRole != null && IsManagerRole(newRole))
                return "Seul un administrateur peut attribuer ce rôle.";
            if (permissions != null && permissions.Contains(Permissions.ManageUsers))
                return "Seul un administrateur peut accorder le droit de gérer les utilisateurs.";
            if (!string.IsNullOrEmpty(targetUserId))
            {
                var targetRole = await context.Users.AsNoTracking().Where(u => u.Id == targetUserId).Select(u => u.Role).FirstOrDefaultAsync();
                if (targetRole != null && IsManagerRole(targetRole))
                    return "Seul un administrateur peut modifier ce compte.";
            }
            return null;
        }

        public async Task AuditAsync(string operation, string targetUserId, string? targetName, object? metadata = null)
        {
            // The database audit trail is the record of reference; the security log mirrors it so account
            // administration can be searched alongside sign-ins and refusals
            logger.LogSecurityEvent(LogLevel.Information, SecurityEvents.UserAdministration,
                "User administration {Operation} on user {TargetUserId} by {ActorUserId}",
                operation, targetUserId, httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous");
            try
            {
                var http = httpContextAccessor.HttpContext;
                var user = http?.User;
                context.AuditLogs.Add(new AuditLog
                {
                    Timestamp = DateTime.UtcNow,
                    UserId = user?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous",
                    UserEmail = user?.FindFirst(ClaimTypes.Email)?.Value,
                    UserRole = user?.FindFirst(ClaimTypes.Role)?.Value,
                    Operation = operation,
                    ResourceType = nameof(User),
                    ResourceId = targetUserId,
                    ResourceName = targetName,
                    Result = AuditResults.Success,
                    ClientIpAddress = http?.Connection.RemoteIpAddress?.ToString(),
                    UserAgent = http?.Request.Headers.UserAgent.ToString(),
                    RequestId = http?.TraceIdentifier,
                    Metadata = metadata == null ? null : JsonSerializer.Serialize(metadata),
                    Category = AuditCategories.Security,
                    Severity = operation == UserAuditOperations.Delete ? AuditSeverity.Medium : AuditSeverity.Information,
                    IsSecurityEvent = true,
                });
                await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Could not write audit entry {Operation} for user {UserId}", operation, targetUserId);
            }
        }
    }
}
