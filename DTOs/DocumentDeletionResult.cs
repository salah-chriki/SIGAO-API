namespace sigao.api.DTOs
{
    /// <summary>
    /// Response model for document deletion operations
    /// </summary>
    public class DocumentDeletionResult
    {
        /// <summary>
        /// Whether the deletion operation was successful
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// The ID of the deleted document
        /// </summary>
        public string? DocumentId { get; set; }

        /// <summary>
        /// Name of the deleted document
        /// </summary>
        public string? DocumentName { get; set; }

        /// <summary>
        /// Timestamp when the deletion occurred
        /// </summary>
        public DateTime DeletionTimestamp { get; set; }

        /// <summary>
        /// Error message if deletion failed
        /// </summary>
        public string? ErrorMessage { get; set; }

        /// <summary>
        /// Error code if deletion failed
        /// </summary>
        public string? ErrorCode { get; set; }

        /// <summary>
        /// Additional details about the deletion operation
        /// </summary>
        public string? Details { get; set; }
    }
}
