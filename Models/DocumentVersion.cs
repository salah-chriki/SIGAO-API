using System.ComponentModel.DataAnnotations;

namespace sigao.api.Models
{
    /// <summary>
    /// One file a document has had, append-only (document versions, step 2, 2026-11-16). A replacement adds a row and keeps
    /// the earlier file on disk, so a reading record or a review decision always points at bytes that still exist. Written
    /// by <see cref="sigao.api.Data.DocumentVersionInterceptor"/> whenever a document is added or its file changes, whatever
    /// the code path; never updated afterwards, except the hash the backfill fills in for rows it rebuilt.
    /// </summary>
    public class DocumentVersion : BaseEntity
    {
        [Required]
        [MaxLength(450)]
        public string DocumentId { get; set; } = string.Empty;

        /// <summary>Same number as Document.FileVersion had while this file was current (1, 2, …).</summary>
        public int Number { get; set; }

        /// <summary>Where the file is stored (the document's Url at the time).</summary>
        [Required]
        [MaxLength(2000)]
        public string StoragePath { get; set; } = string.Empty;

        /// <summary>The document's name while this file was current (it carries the format: x.pdf, x.docx).</summary>
        [Required]
        [MaxLength(255)]
        public string FileName { get; set; } = string.Empty;

        public long Size { get; set; }

        [MaxLength(255)]
        public string? ContentType { get; set; }

        /// <summary>SHA-256 of the stored bytes, upper-case hex. Null only when the file could not be read when recorded.</summary>
        [MaxLength(64)]
        public string? Sha256 { get; set; }

        /// <summary>Who put this file in the dossier (the replacer for a replacement, not the document's owner).</summary>
        [MaxLength(450)]
        public string? UploadedBy { get; set; }

        /// <summary>
        /// Rebuilt by the migration from the document as it was on 2026-11-16: the current file only (earlier files had been
        /// deleted by the old replace), with the document's last change date as its date.
        /// </summary>
        public bool Backfilled { get; set; }
    }
}
