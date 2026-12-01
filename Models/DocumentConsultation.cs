using System.ComponentModel.DataAnnotations;

/// <summary>
/// A user read one version of a document while the DAO was at a given stage (ux-audit phase 3, decision 5).
/// Replacing the file bumps Document.FileVersion, so earlier records no longer count.
/// </summary>
public class DocumentConsultation : BaseEntity
{
    [Required]
    [MaxLength(450)]
    public string DocumentId { get; set; } = string.Empty;

    public int FileVersion { get; set; }

    [Required]
    [MaxLength(450)]
    public string UserId { get; set; } = string.Empty;

    // Who the reader was at the time (no foreign key: like AuditLogs, the record outlives the account)
    [MaxLength(255)]
    public string? UserName { get; set; }

    [MaxLength(50)]
    public string? UserRole { get; set; }

    [Required]
    [MaxLength(64)]
    public string Stage { get; set; } = string.Empty;

    /// <summary>"preview" (shown in the page) or "download" (formats with no preview).</summary>
    [Required]
    [MaxLength(16)]
    public string Method { get; set; } = "preview";

    public DateTime ConsultedAt { get; set; } = DateTime.UtcNow;
}
