using System;

namespace sigao.api.Exceptions
{
    /// <summary>
    /// Exception thrown when document ownership validation fails
    /// </summary>
    public class DocumentOwnershipException : Exception
    {
        /// <summary>
        /// Error code for programmatic handling
        /// </summary>
        public string ErrorCode { get; }

        /// <summary>
        /// Document ID that caused the ownership violation
        /// </summary>
        public string DocumentId { get; }

        /// <summary>
        /// User ID that attempted the unauthorized operation
        /// </summary>
        public string UserId { get; }

        /// <summary>
        /// Operation that was attempted (modify, delete, etc.)
        /// </summary>
        public string Operation { get; }

        /// <summary>
        /// Initializes a new instance of DocumentOwnershipException
        /// </summary>
        /// <param name="message">The error message</param>
        /// <param name="errorCode">The error code</param>
        /// <param name="documentId">The document ID</param>
        /// <param name="userId">The user ID</param>
        /// <param name="operation">The attempted operation</param>
        public DocumentOwnershipException(string message, string errorCode, string documentId, string userId, string operation)
            : base(message)
        {
            ErrorCode = errorCode;
            DocumentId = documentId;
            UserId = userId;
            Operation = operation;
        }

        /// <summary>
        /// Initializes a new instance of DocumentOwnershipException with inner exception
        /// </summary>
        /// <param name="message">The error message</param>
        /// <param name="errorCode">The error code</param>
        /// <param name="documentId">The document ID</param>
        /// <param name="userId">The user ID</param>
        /// <param name="operation">The attempted operation</param>
        /// <param name="innerException">The inner exception</param>
        public DocumentOwnershipException(string message, string errorCode, string documentId, string userId, string operation, Exception innerException)
            : base(message, innerException)
        {
            ErrorCode = errorCode;
            DocumentId = documentId;
            UserId = userId;
            Operation = operation;
        }
    }
}
