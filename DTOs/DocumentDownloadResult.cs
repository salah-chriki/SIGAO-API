namespace sigao.api.DTOs
{
    /// <summary>
    /// Response model for document download operations
    /// </summary>
    public class DocumentDownloadResult
    {
        /// <summary>
        /// Whether the download operation was successful
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// File stream for the document content
        /// </summary>
        public Stream? FileStream { get; set; }

        /// <summary>
        /// Original file name
        /// </summary>
        public string? FileName { get; set; }

        /// <summary>
        /// MIME content type of the file
        /// </summary>
        public string? ContentType { get; set; }

        /// <summary>
        /// Size of the file in bytes
        /// </summary>
        public long FileSize { get; set; }

        /// <summary>
        /// ETag for caching purposes
        /// </summary>
        public string? ETag { get; set; }

        /// <summary>
        /// Last modified date for caching
        /// </summary>
        public DateTime? LastModified { get; set; }

        /// <summary>
        /// Error message if operation failed
        /// </summary>
        public string? ErrorMessage { get; set; }

        /// <summary>
        /// Error code if operation failed
        /// </summary>
        public string? ErrorCode { get; set; }
    }
}
