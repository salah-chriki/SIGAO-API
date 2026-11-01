using sigao.api.DTOs;

namespace sigao.api.Interfaces
{
    /// <summary>
    /// Service interface for audit logging operations
    /// </summary>
    public interface IAuditLogService
    {
        /// <summary>
        /// Logs an operation to the audit log
        /// </summary>
        /// <param name="entry">Audit log entry to record</param>
        Task LogOperationAsync(AuditLogEntry entry);

        /// <summary>
        /// Queries audit logs with filtering and pagination
        /// </summary>
        /// <param name="query">Query parameters for filtering audit logs</param>
        /// <returns>Query result with audit logs and pagination info</returns>
        Task<AuditLogQueryResult> QueryAuditLogsAsync(AuditLogQuery query);
    }
}
