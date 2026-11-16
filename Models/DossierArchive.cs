using System.ComponentModel.DataAnnotations;

namespace sigao.api.Models
{
    /// <summary>
    /// The archive record of a dossier, written once, in the same transaction as the stage change that ends its
    /// contractualisation (document versions, step 4, 2026-11-16). From then on its documents can't be changed by anyone
    /// (DossierPolicy.IsFrozenStage) and the dossier can't be deleted. The manifest (every document, every version with
    /// its SHA-256, every review decision and point) is stored as frozen, with its own SHA-256, so a later check can
    /// prove nothing moved. SIGAO never deletes an archived dossier: elimination is the archive service's decision under
    /// ONSSA's calendrier de conservation (loi 69-99 art. 9), which the retention category maps to a duration.
    /// </summary>
    public class DossierArchive : BaseEntity
    {
        [Required, MaxLength(450)] public string ProjectId { get; set; } = string.Empty;

        public DateTime FrozenAt { get; set; }
        [MaxLength(450)] public string? FrozenBy { get; set; }
        [MaxLength(64)] public string? FrozenFromStage { get; set; }
        [Required, MaxLength(64)] public string FrozenToStage { get; set; } = string.Empty;

        /// <summary>One of <see cref="RetentionCategories"/>: what the archive service maps to a retention duration.</summary>
        [Required, MaxLength(40)] public string RetentionCategory { get; set; } = string.Empty;

        /// <summary>The manifest as frozen (canonical JSON).</summary>
        [Required] public string Manifest { get; set; } = string.Empty;

        [Required, MaxLength(64)] public string ManifestSha256 { get; set; } = string.Empty;

        /// <summary>Rebuilt by the --migrate backfill for a dossier already past contractualisation before 2026-11-16.</summary>
        public bool Backfilled { get; set; }

        // Legal hold: a flag for the archive service (no elimination while set), set by an administrator with a reason
        public bool LegalHold { get; set; }
        [MaxLength(1000)] public string? LegalHoldReason { get; set; }
        [MaxLength(450)] public string? LegalHoldBy { get; set; }
        public DateTime? LegalHoldAt { get; set; }
    }

    public static class RetentionCategories
    {
        /// <summary>A tender that ended in a contract.</summary>
        public const string Marche = "marche";
        /// <summary>A tender closed without a contract (appel d'offres infructueux).</summary>
        public const string Infructueux = "appel_infructueux";
    }
}
