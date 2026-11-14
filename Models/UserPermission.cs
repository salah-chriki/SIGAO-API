namespace sigao.api.Models
{
    /// <summary>
    /// Represents a user-specific permission override.
    /// When IsGranted is true, the permission is explicitly granted to the user.
    /// When IsGranted is false, the permission is explicitly revoked from the user.
    /// </summary>
    public class UserPermission : BaseEntity
    {
        public string UserId { get; set; } = string.Empty;
        public User? User { get; set; }

        public string Permission { get; set; } = string.Empty;

        /// <summary>
        /// True to grant the permission, false to revoke it.
        /// </summary>
        public bool IsGranted { get; set; }
    }
}
