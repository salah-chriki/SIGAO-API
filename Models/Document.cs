using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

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

    // Navigation property
    public User? UploadedByUser { get; set; }
}

public enum DocumentCategory
{
    DossierAppelOffres,
    CahierClausesTechniquesParticulieres,
    ReglementConsultation,
    PlansTechniques,
    SpecificationsFonctionnelles,
    Contrat,
    Autre,
}
