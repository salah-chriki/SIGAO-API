using System.ComponentModel.DataAnnotations;

namespace sigao.api.Models
{
    public class DocumentManagementOptions
    {
        [Required]
        public string StoragePath { get; set; } = "uploads/documents";

        [Range(1, long.MaxValue, ErrorMessage = "MaxFileSize must be greater than 0")]
        public long MaxFileSize { get; set; } = 10 * 1024 * 1024; // 10MB

        [Required]
        [MinLength(1, ErrorMessage = "At least one MIME type must be allowed")]
        public string[] AllowedMimeTypes { get; set; } = [
            "application/pdf",
            "application/msword",
            "application/vnd.ms-excel",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "image/jpeg",
            "image/png",
            "text/plain"
        ];

        [Range(1, int.MaxValue)]
        public int MaxConcurrentUploads { get; set; } = 5;

        public bool EnableVirusScan { get; set; }

        public bool EnableContentValidation { get; set; } = true;

        public bool EnableRangeRequests { get; set; } = true;

        public bool EnableETagCaching { get; set; } = true;

        [Range(1, 365)]
        public int CacheDurationDays { get; set; } = 30;

        public string[] RequiredCategories { get; set; } = [];

        /// <summary>
        /// "Documents du DAO" v2 rules (ux-audit phase 3): role x stage edit rights on the server, required pieces
        /// before submitting to the SM, validators must have read each required piece (current file version) before
        /// moving the DAO on, and the SM may fix files whose uploader is inactive. On by default; switch off together
        /// with the frontend flag NEXT_PUBLIC_DAO_DOCUMENTS_V2=0.
        /// </summary>
        public bool DossierV2Enabled { get; set; } = true;

        /// <summary>
        /// Per-version reviews, the rules that need the review screens (document versions, step 3): a validator moves the
        /// DAO on only once every piece they review has a decision at their stage, and a return for correction names at
        /// least one « non conforme » version or missing piece. On by default since the web app shows reviews (step 5);
        /// switch off with the documents v2 flag. The rules that only apply once reviews exist (no move past a « non
        /// conforme » version, resubmission answers every motif) are on whenever DossierV2Enabled is.
        /// </summary>
        public bool VersionReviewsRequired { get; set; } = true;

        public DocumentSecurityOptions Security { get; set; } = new();

        public DocumentPerformanceOptions Performance { get; set; } = new();
    }

    public class DocumentSecurityOptions
    {
        public bool EnablePathTraversalProtection { get; set; } = true;

        public bool EnableContentTypeValidation { get; set; } = true;

        public bool EnableFileSizeValidation { get; set; } = true;

        public bool LogSecurityEvents { get; set; } = true;

        public string[] BlockedFileExtensions { get; set; } = [".exe", ".bat", ".cmd", ".scr", ".vbs"];
    }

    public class DocumentPerformanceOptions
    {
        [Range(1024, int.MaxValue)]
        public int BufferSize { get; set; } = 8192;

        [Range(1, 100)]
        public int MaxRetryAttempts { get; set; } = 3;

        [Range(100, 30000)]
        public int TimeoutMilliseconds { get; set; } = 5000;

        public bool EnableCompression { get; set; } = true;
    }
}
