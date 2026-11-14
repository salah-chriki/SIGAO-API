namespace sigao.api.Models
{
    /// <summary>
    /// The roles an account can hold, spelled as the code compares them (SIGAO-3 src/lib/types.ts UserRole). Role
    /// checks compare the exact string, so an account is only ever stored with one of these spellings: "admin" or
    /// "Admin " used to be accepted by user management and then matched [RequireRole("Admin")], which ignored case.
    /// </summary>
    public static class UserRoles
    {
        public const string Admin = "Admin";
        public const string FunctionalAdmin = "FunctionalAdmin";

        public static readonly IReadOnlyList<string> All =
            [Admin, FunctionalAdmin, "Consultant", "ST", "SM", "CE", "SB", "SOR", "TP"];

        /// <summary>The canonical spelling of a known role (case and surrounding spaces ignored), else null.</summary>
        public static string? Canonical(string? role)
        {
            var trimmed = role?.Trim();
            return string.IsNullOrEmpty(trimmed) ? null : All.FirstOrDefault(r => r.Equals(trimmed, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>The canonical spelling, or an ArgumentException (answered with 400) for an unknown role.</summary>
        public static string Require(string? role) =>
            Canonical(role) ?? throw new ArgumentException($"Unknown role '{role}'. Valid roles: {string.Join(", ", All)}");
    }
}
