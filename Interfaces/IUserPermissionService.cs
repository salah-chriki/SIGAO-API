using sigao.api.Models;

namespace sigao.api.Interfaces
{
    /// <summary>
    /// Service for managing user permissions (system-level permissions like ManageUsers, AccessAOHistory).
    /// </summary>
    public interface IUserPermissionService
    {
        /// <summary>
        /// Checks if a user has a specific permission.
        /// Takes into account role-based defaults and user-specific overrides.
        /// </summary>
        Task<bool> HasPermissionAsync(string userId, string permission);

        /// <summary>
        /// Gets all effective permissions for a user.
        /// Combines role-based defaults with user-specific overrides.
        /// </summary>
        Task<IReadOnlyList<string>> GetUserPermissionsAsync(string userId);

        /// <summary>
        /// Gets all effective permissions for a user based on their role and overrides.
        /// Used when user data is already available (e.g., from claims).
        /// </summary>
        IReadOnlyList<string> GetEffectivePermissions(string role, IEnumerable<UserPermission>? userOverrides);

        /// <summary>
        /// Grants a permission to a user (creates an override).
        /// </summary>
        Task GrantPermissionAsync(string userId, string permission);

        /// <summary>
        /// Revokes a permission from a user (creates an override).
        /// </summary>
        Task RevokePermissionAsync(string userId, string permission);

        /// <summary>
        /// Removes a permission override for a user (reverts to role default).
        /// </summary>
        Task RemovePermissionOverrideAsync(string userId, string permission);

        /// <summary>
        /// Gets all permission overrides for a user.
        /// </summary>
        Task<IReadOnlyList<UserPermission>> GetUserPermissionOverridesAsync(string userId);

        /// <summary>
        /// Synchronizes user permission overrides for a payload based on role defaults.
        /// </summary>
        Task SyncPermissionsForRoleAsync(string userId, string role, IEnumerable<string>? requestedPermissions);
    }
}
