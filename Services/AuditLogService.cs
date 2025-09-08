using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using sigao.api.Data;
using sigao.api.Interfaces;
using sigao.api.Models;
using sigao.api.DTOs;

namespace sigao.api.Services
{
    /// <summary>
    /// Service for comprehensive audit logging of document operations
    /// </summary>
    public class AuditLogService : IAuditLogService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<AuditLogService> _logger;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AuditLogService(
            AppDbContext context,
            ILogger<AuditLogService> logger,
            IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _logger = logger;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task LogOperationAsync(AuditLogEntry entry)
        {
            try
            {
                var auditLog = new AuditLog
                {
                    Timestamp = entry.Timestamp ?? DateTime.UtcNow,
                    UserId = entry.UserId,
                    UserEmail = entry.UserEmail,
                    UserRole = entry.UserRole,
                    Operation = entry.Operation,
                    ResourceType = entry.ResourceType,
                    ResourceId = entry.ResourceId,
                    ResourceName = entry.ResourceName,
                    Result = entry.Result,
                    StatusCode = entry.StatusCode,
                    ErrorMessage = entry.ErrorMessage,
                    ErrorCode = entry.ErrorCode,
                    DurationMs = entry.DurationMs,
                    Category = entry.Category ?? AuditCategories.Document,
                    Severity = entry.Severity ?? AuditSeverity.Information,
                    IsSecurityEvent = entry.IsSecurityEvent
                };

                // Add HTTP context information if available
                var httpContext = _httpContextAccessor.HttpContext;
                if (httpContext != null)
                {
                    auditLog.ClientIpAddress = GetClientIpAddress(httpContext);
                    auditLog.UserAgent = httpContext.Request.Headers["User-Agent"].FirstOrDefault();
                    auditLog.RequestId = httpContext.TraceIdentifier;
                }

                // Serialize metadata and changes
                if (entry.Metadata != null)
                {
                    auditLog.Metadata = JsonSerializer.Serialize(entry.Metadata);
                }

                if (entry.Changes != null)
                {
                    auditLog.Changes = JsonSerializer.Serialize(entry.Changes);
                }

                _context.AuditLogs.Add(auditLog);
                await _context.SaveChangesAsync();

                _logger.LogDebug("Audit log entry created: {Operation} on {ResourceType} {ResourceId} by user {UserId}", 
                    entry.Operation, entry.ResourceType, entry.ResourceId, entry.UserId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create audit log entry for operation {Operation} by user {UserId}", 
                    entry.Operation, entry.UserId);
            }
        }

        public async Task<AuditLogQueryResult> QueryAuditLogsAsync(AuditLogQuery query)
        {
            try
            {
                var queryable = _context.AuditLogs.AsQueryable();

                // Apply filters
                if (!string.IsNullOrEmpty(query.UserId))
                {
                    queryable = queryable.Where(a => a.UserId == query.UserId);
                }

                if (!string.IsNullOrEmpty(query.Operation))
                {
                    queryable = queryable.Where(a => a.Operation == query.Operation);
                }

                if (!string.IsNullOrEmpty(query.ResourceType))
                {
                    queryable = queryable.Where(a => a.ResourceType == query.ResourceType);
                }

                if (!string.IsNullOrEmpty(query.ResourceId))
                {
                    queryable = queryable.Where(a => a.ResourceId == query.ResourceId);
                }

                if (query.StartDate.HasValue)
                {
                    queryable = queryable.Where(a => a.Timestamp >= query.StartDate.Value);
                }

                if (query.EndDate.HasValue)
                {
                    queryable = queryable.Where(a => a.Timestamp <= query.EndDate.Value);
                }

                if (!string.IsNullOrEmpty(query.Result))
                {
                    queryable = queryable.Where(a => a.Result == query.Result);
                }

                if (!string.IsNullOrEmpty(query.Category))
                {
                    queryable = queryable.Where(a => a.Category == query.Category);
                }

                if (query.IsSecurityEvent.HasValue)
                {
                    queryable = queryable.Where(a => a.IsSecurityEvent == query.IsSecurityEvent.Value);
                }

                // Get total count
                var totalCount = await queryable.CountAsync();

                // Apply sorting
                queryable = query.SortBy?.ToLower() switch
                {
                    "timestamp" => query.SortOrder == "asc" 
                        ? queryable.OrderBy(a => a.Timestamp) 
                        : queryable.OrderByDescending(a => a.Timestamp),
                    "operation" => query.SortOrder == "asc" 
                        ? queryable.OrderBy(a => a.Operation) 
                        : queryable.OrderByDescending(a => a.Operation),
                    "user" => query.SortOrder == "asc" 
                        ? queryable.OrderBy(a => a.UserEmail) 
                        : queryable.OrderByDescending(a => a.UserEmail),
                    "result" => query.SortOrder == "asc" 
                        ? queryable.OrderBy(a => a.Result) 
                        : queryable.OrderByDescending(a => a.Result),
                    _ => queryable.OrderByDescending(a => a.Timestamp)
                };

                // Apply pagination
                var auditLogs = await queryable
                    .Skip(query.Offset)
                    .Take(query.Limit)
                    .ToListAsync();

                return new AuditLogQueryResult
                {
                    AuditLogs = auditLogs.Select(MapToDto),
                    TotalCount = totalCount,
                    Offset = query.Offset,
                    Limit = query.Limit
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error querying audit logs");
                throw new InvalidOperationException("Failed to query audit logs", ex);
            }
        }

        private string GetClientIpAddress(HttpContext httpContext)
        {
            // Check for forwarded IP first (in case of proxy/load balancer)
            var forwardedFor = httpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrEmpty(forwardedFor))
            {
                return forwardedFor.Split(',')[0].Trim();
            }

            var realIp = httpContext.Request.Headers["X-Real-IP"].FirstOrDefault();
            if (!string.IsNullOrEmpty(realIp))
            {
                return realIp;
            }

            return httpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
        }

        private AuditLogDto MapToDto(AuditLog auditLog)
        {
            return new AuditLogDto
            {
                Id = auditLog.Id,
                Timestamp = auditLog.Timestamp,
                UserId = auditLog.UserId,
                UserEmail = auditLog.UserEmail,
                UserRole = auditLog.UserRole,
                Operation = auditLog.Operation,
                ResourceType = auditLog.ResourceType,
                ResourceId = auditLog.ResourceId,
                ResourceName = auditLog.ResourceName,
                Result = auditLog.Result,
                StatusCode = auditLog.StatusCode,
                ErrorMessage = auditLog.ErrorMessage,
                ErrorCode = auditLog.ErrorCode,
                ClientIpAddress = auditLog.ClientIpAddress,
                UserAgent = auditLog.UserAgent,
                RequestId = auditLog.RequestId,
                DurationMs = auditLog.DurationMs,
                Category = auditLog.Category,
                Severity = auditLog.Severity,
                IsSecurityEvent = auditLog.IsSecurityEvent,
                Metadata = !string.IsNullOrEmpty(auditLog.Metadata) 
                    ? JsonSerializer.Deserialize<Dictionary<string, object>>(auditLog.Metadata) 
                    : null,
                Changes = !string.IsNullOrEmpty(auditLog.Changes) 
                    ? JsonSerializer.Deserialize<Dictionary<string, object>>(auditLog.Changes) 
                    : null
            };
        }
    }
}