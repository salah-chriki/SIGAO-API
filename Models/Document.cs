using System.ComponentModel.DataAnnotations;

public class Document : BaseEntity
{
    [Required]
    [MaxLength(255)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(2048)]
    public string Url { get; set; } = string.Empty;

    [Range(0, long.MaxValue)]
    public long Size { get; set; }

    [Required]
    public DocumentCategory Category { get; set; }

    [MaxLength(255)]
    public string? Type { get; set; } // mime type

    [Required]
    [MaxLength(450)]
    public string DocumentableId { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string DocumentableType { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    // Ownership tracking
    [MaxLength(450)]
    public string? UploadedBy { get; set; }

    /// <summary>Bumped each time the file itself is replaced, so a reading record belongs to one version of the file.</summary>
    public int FileVersion { get; set; } = 1;

    // Withdrawal replaces deletion (document versions, step 2): the row, its files and its reading records stay; a
    // global query filter hides withdrawn documents from every ordinary query.
    public DateTime? WithdrawnAt { get; set; }

    [MaxLength(450)]
    public string? WithdrawnBy { get; set; }

    [MaxLength(1000)]
    public string? WithdrawalReason { get; set; }

    public void Withdraw(string userId, string? reason)
    {
        WithdrawnAt = DateTime.UtcNow;
        WithdrawnBy = userId;
        WithdrawalReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        UpdatedAt = WithdrawnAt.Value;
    }

    // Navigation property
    public User? UploadedByUser { get; set; }
}

public enum DocumentCategory
{
    Cps,
    Rc,
    NoteDePresentation,
    AvisDeLAppelDOffre,
    Marche,
    Os,
    AccordDg,
    Autre,
}
