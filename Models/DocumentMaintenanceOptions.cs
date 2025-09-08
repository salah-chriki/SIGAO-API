using System.ComponentModel.DataAnnotations;

namespace sigao.api.Models
{
    /// <summary>
    /// Configuration options for document maintenance background service
    /// </summary>
    public class DocumentMaintenanceOptions
    {
        /// <summary>
        /// Storage path for documents
        /// </summary>
        [Required]
        public string StoragePath { get; set; } = "uploads/documents";

        /// <summary>
        /// Interval in hours between cleanup runs
        /// </summary>
        [Range(1, 168, ErrorMessage = "Cleanup interval must be between 1 and 168 hours (1 week)")]
        public int CleanupIntervalHours { get; set; } = 24;

        /// <summary>
        /// Minimum age in days for files to be considered for orphaned cleanup
        /// </summary>
        [Range(1, 365, ErrorMessage = "Orphaned file minimum age must be between 1 and 365 days")]
        public int OrphanedFileMinAgeDays { get; set; } = 7;

        /// <summary>
        /// Interval in days between file integrity checks
        /// </summary>
        [Range(1, 365, ErrorMessage = "Integrity check interval must be between 1 and 365 days")]
        public int IntegrityCheckIntervalDays { get; set; } = 30;

        /// <summary>
        /// Maximum number of files to validate per integrity check run
        /// </summary>
        [Range(1, 10000, ErrorMessage = "Max files to validate must be between 1 and 10000")]
        public int MaxFilesToValidatePerRun { get; set; } = 100;

        /// <summary>
        /// Whether to enable automatic cleanup of orphaned files
        /// </summary>
        public bool EnableOrphanedFileCleanup { get; set; } = true;

        /// <summary>
        /// Whether to enable file integrity validation
        /// </summary>
        public bool EnableIntegrityValidation { get; set; } = true;

        /// <summary>
        /// Whether to enable file system optimization
        /// </summary>
        public bool EnableFileSystemOptimization { get; set; } = true;

        /// <summary>
        /// Whether to enable progress tracking cleanup
        /// </summary>
        public bool EnableProgressTrackingCleanup { get; set; } = true;

        /// <summary>
        /// Maximum age in hours for progress tracking sessions before cleanup
        /// </summary>
        [Range(1, 168, ErrorMessage = "Progress tracking max age must be between 1 and 168 hours")]
        public int ProgressTrackingMaxAgeHours { get; set; } = 24;

        /// <summary>
        /// Whether to log detailed maintenance statistics
        /// </summary>
        public bool EnableDetailedLogging { get; set; } = false;
    }
}