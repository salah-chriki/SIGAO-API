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
