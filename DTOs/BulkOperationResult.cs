namespace sigao.api.DTOs
{
    /// <summary>
    /// Response model for bulk operations on documents
    /// </summary>
    public class BulkOperationResult
    {
        /// <summary>
        /// Whether the overall bulk operation was successful
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Type of operation performed
        /// </summary>
        public string Operation { get; set; } = string.Empty;

        /// <summary>
        /// Statistical summary of the operation results
        /// </summary>
        public BulkOperationStats Results { get; set; } = new BulkOperationStats();

        /// <summary>
        /// Detailed results for each document
        /// </summary>
        public IEnumerable<BulkOperationDetail> Details { get; set; } = new List<BulkOperationDetail>();

        /// <summary>
        /// Timestamp when the operation completed
        /// </summary>
        public DateTime CompletedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Duration of the operation
        /// </summary>
        public TimeSpan Duration { get; set; }
    }

    /// <summary>
    /// Statistical summary of bulk operation results
    /// </summary>
    public class BulkOperationStats
    {
        /// <summary>
        /// Total number of documents processed
        /// </summary>
        public int Processed { get; set; }

        /// <summary>
        /// Number of successful operations
        /// </summary>
        public int Successful { get; set; }

        /// <summary>
        /// Number of failed operations
        /// </summary>
        public int Failed { get; set; }

        /// <summary>
        /// Number of skipped operations (e.g., due to permissions)
        /// </summary>
        public int Skipped { get; set; }
    }

    /// <summary>
    /// Detailed result for individual document operation
    /// </summary>
    public class BulkOperationDetail
    {
        /// <summary>
        /// Document ID that was processed
        /// </summary>
        public string DocumentId { get; set; } = string.Empty;

        /// <summary>
        /// Document name for reference
        /// </summary>
        public string? DocumentName { get; set; }

        /// <summary>
        /// Status of the operation (success, error, skipped)
        /// </summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>
        /// Human-readable message about the operation result
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Error details if the operation failed
        /// </summary>
        public ErrorDetail? Error { get; set; }
    }

    /// <summary>
    /// Error details for failed operations
    /// </summary>
    public class ErrorDetail
    {
        /// <summary>
        /// Error code for programmatic handling
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Detailed error message
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Additional error context
        /// </summary>
        public Dictionary<string, object>? AdditionalInfo { get; set; }
    }
}
