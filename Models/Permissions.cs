namespace sigao.api.Models
{
    /// <summary>
    /// Defines all available permissions in the system.
    /// </summary>
    public static class Permissions
    {
        public const string ManageUsers = "ManageUsers";
        public const string AccessAOHistory = "AccessAOHistory";
        /// <summary>Review the user consultation's submissions (/admin/consultation).</summary>
        public const string ReviewFeedback = "ReviewFeedback";

        /// <summary>
        /// Returns all defined permissions.
        /// </summary>
        public static IReadOnlyList<string> All =>
        [
            ManageUsers,
            AccessAOHistory,
            ReviewFeedback
        ];

        /// <summary>
        /// Returns the default permissions for a given role.
        /// Admin role gets all permissions by default.
        /// </summary>
        public static IReadOnlyList<string> GetDefaultPermissionsForRole(string role)
        {
            return role switch
            {
                "Admin" => All,
                // user managers (the web's default grants: user-permissions.ts roleHasDefaultPermission)
                "FunctionalAdmin" => [ManageUsers, ReviewFeedback],
                "Consultant" => [AccessAOHistory],
                "ST" => [AccessAOHistory],
                "SM" => [AccessAOHistory],
                "CE" => [AccessAOHistory],
                "SB" => [AccessAOHistory],
                "SOR" => [AccessAOHistory],
                "TP" => [AccessAOHistory],
                _ => []
            };
        }

        /// <summary>
        /// Checks if a permission name is valid.
        /// </summary>
        public static bool IsValidPermission(string permission)
        {
            return All.Contains(permission);
        }

        /// <summary>
        /// Gets effective permissions for a user based on role defaults and user overrides.
        /// </summary>
        public static IReadOnlyList<string> GetEffectivePermissions(string role, IEnumerable<UserPermission>? userOverrides)
        {
            // Admin has all permissions
            if (role == "Admin")
            {
                return All;
            }

            // Start with role defaults
            var permissions = new HashSet<string>(GetDefaultPermissionsForRole(role));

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
    }
}
