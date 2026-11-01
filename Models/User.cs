using sigao.api.Models;

public class User : BaseEntity
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string? DirectionId { get; set; }
    public Direction? Direction { get; set; }
    public string? DivisionId { get; set; }
    public Division? Division { get; set; }
    public ICollection<UserProjectAccess>? ProjectAccesses { get; set; } = new List<UserProjectAccess>();
    public ICollection<UserPermission>? Permissions { get; set; } = new List<UserPermission>();
    public DateTime? LastLoginAt { get; set; }
    public int FailedLoginAttempts { get; set; }
    public DateTime? LockedUntil { get; set; }
    // Password expiration fields
    public DateTime? PasswordLastChangedAt { get; set; }
    public bool ForcePasswordChange { get; set; } = false;

    // Password reset fields
    public string? PasswordResetToken { get; set; }
    public DateTime? PasswordResetTokenExpiry { get; set; }
}
