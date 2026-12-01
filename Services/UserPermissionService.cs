using Microsoft.EntityFrameworkCore;
using sigao.api.Data;
using sigao.api.Interfaces;
using sigao.api.Models;

namespace sigao.api.Services
{
    /// <summary>
    /// Service for managing user permissions with role-based defaults and user-specific overrides.
    /// </summary>
    public class UserPermissionService : IUserPermissionService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<UserPermissionService> _logger;

        public UserPermissionService(AppDbContext context, ILogger<UserPermissionService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<bool> HasPermissionAsync(string userId, string permission)
        {
            var user = await _context.Users
                .Include(u => u.Permissions)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                _logger.LogWarning("User {UserId} not found when checking permission {Permission}", userId, permission);
                return false;
            }

            // Admin has all permissions
            if (user.Role == "Admin")
            {
                return true;
            }

            var effectivePermissions = GetEffectivePermissions(user.Role, user.Permissions);
            return effectivePermissions.Contains(permission);
        }

        public async Task<IReadOnlyList<string>> GetUserPermissionsAsync(string userId)
        {
            var user = await _context.Users
                .Include(u => u.Permissions)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                _logger.LogWarning("User {UserId} not found when getting permissions", userId);
                return [];
            }

            // Admin has all permissions
            if (user.Role == "Admin")
            {
                return Permissions.All;
            }

            return GetEffectivePermissions(user.Role, user.Permissions);
        }

        public IReadOnlyList<string> GetEffectivePermissions(string role, IEnumerable<UserPermission>? userOverrides)
        {
            // Admin has all permissions
            if (role == "Admin")
            {
                return Permissions.All;
            }

            // Start with role defaults
            var permissions = new HashSet<string>(Permissions.GetDefaultPermissionsForRole(role));

            // Apply user overrides
            if (userOverrides != null)
            {
                foreach (var overridePermission in userOverrides)
                {
                    if (overridePermission.IsGranted)
                    {
                        permissions.Add(overridePermission.Permission);
                    }
                    else
                    {
                        permissions.Remove(overridePermission.Permission);
                    }
                }
            }

            return [.. permissions];
        }

        public async Task GrantPermissionAsync(string userId, string permission)
        {
            if (!Permissions.IsValidPermission(permission))
            {
                throw new ArgumentException($"Invalid permission: {permission}", nameof(permission));
            }

            var existingOverride = await _context.UserPermissions
                .FirstOrDefaultAsync(up => up.UserId == userId && up.Permission == permission);

            if (existingOverride != null)
            {
                existingOverride.IsGranted = true;
                existingOverride.UpdatedAt = DateTime.UtcNow;
            }
            else
            {
                _context.UserPermissions.Add(new UserPermission
                {
                    UserId = userId,
                    Permission = permission,
                    IsGranted = true
                });
            }

            await _context.SaveChangesAsync();
            _logger.LogInformation("Granted permission {Permission} to user {UserId}", permission, userId);
        }

        public async Task RevokePermissionAsync(string userId, string permission)
        {
            if (!Permissions.IsValidPermission(permission))
            {
                throw new ArgumentException($"Invalid permission: {permission}", nameof(permission));
            }

            var existingOverride = await _context.UserPermissions
                .FirstOrDefaultAsync(up => up.UserId == userId && up.Permission == permission);

            if (existingOverride != null)
            {
                existingOverride.IsGranted = false;
                existingOverride.UpdatedAt = DateTime.UtcNow;
            }
            else
            {
                _context.UserPermissions.Add(new UserPermission
                {
                    UserId = userId,
                    Permission = permission,
                    IsGranted = false
                });
            }

            await _context.SaveChangesAsync();
            _logger.LogInformation("Revoked permission {Permission} from user {UserId}", permission, userId);
        }

        public async Task RemovePermissionOverrideAsync(string userId, string permission)
        {
            var existingOverride = await _context.UserPermissions
                .FirstOrDefaultAsync(up => up.UserId == userId && up.Permission == permission);

            if (existingOverride != null)
            {
                _context.UserPermissions.Remove(existingOverride);
                await _context.SaveChangesAsync();
                _logger.LogInformation("Removed permission override {Permission} for user {UserId}", permission, userId);
            }
        }

        public async Task<IReadOnlyList<UserPermission>> GetUserPermissionOverridesAsync(string userId)
        {
            return await _context.UserPermissions
                .Where(up => up.UserId == userId)
                .ToListAsync();
        }

        public async Task SyncPermissionsForRoleAsync(string userId, string role, IEnumerable<string>? requestedPermissions)
        {
            var normalizedRequestedPermissions = (requestedPermissions ?? [])
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => p.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToHashSet(StringComparer.Ordinal);

            foreach (var permission in normalizedRequestedPermissions)
            {
                if (!Permissions.IsValidPermission(permission))
                {
                    throw new ArgumentException($"Invalid permission: {permission}", nameof(requestedPermissions));
                }
            }

            var roleDefaultPermissions = Permissions.GetDefaultPermissionsForRole(role)
                .ToHashSet(StringComparer.Ordinal);

            var existingOverrides = await _context.UserPermissions
                .Where(up => up.UserId == userId)
                .ToDictionaryAsync(up => up.Permission, StringComparer.Ordinal);

            foreach (var permission in Permissions.All)
            {
                var isDefaultForRole = roleDefaultPermissions.Contains(permission);
                var isSelected = normalizedRequestedPermissions.Contains(permission);

                if (isDefaultForRole)
                {
                    if (isSelected)
                    {
                        if (existingOverrides.TryGetValue(permission, out var defaultOverrideToRemove))
                        {
                            _context.UserPermissions.Remove(defaultOverrideToRemove);
                        }
                    }
                    else if (existingOverrides.TryGetValue(permission, out var defaultOverrideToRevoke))
                    {
                        defaultOverrideToRevoke.IsGranted = false;
                        defaultOverrideToRevoke.UpdatedAt = DateTime.UtcNow;
                    }
                    else
                    {
                        _context.UserPermissions.Add(new UserPermission
                        {
                            UserId = userId,
                            Permission = permission,
                            IsGranted = false
                        });
                    }

                    continue;
                }

                if (isSelected)
                {
                    if (existingOverrides.TryGetValue(permission, out var nonDefaultOverrideToGrant))
                    {
                        nonDefaultOverrideToGrant.IsGranted = true;
                        nonDefaultOverrideToGrant.UpdatedAt = DateTime.UtcNow;
                    }
                    else
                    {
                        _context.UserPermissions.Add(new UserPermission
                        {
                            UserId = userId,
                            Permission = permission,
                            IsGranted = true
                        });
                    }
                }
                else if (existingOverrides.TryGetValue(permission, out var nonDefaultOverrideToRemove))
                {
                    _context.UserPermissions.Remove(nonDefaultOverrideToRemove);
                }
            }

            await _context.SaveChangesAsync();
        }
    }
}
