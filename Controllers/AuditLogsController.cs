using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sigao.api.Attributes;
using sigao.api.Data;
using sigao.api.DTOs;

namespace sigao.api.Controllers
{
    /// <summary>
    /// The audit journal for administrators: document events (upload, replace, update, read, delete) and account
    /// management (creation, changes of role / status / permissions / access, deletion, password resets), newest
    /// first. Workflow decisions stay in each dossier's history (ProjectHistories).
    /// </summary>
    [ApiController]
    [Route("api/audit-logs")]
    [Authorize]
    [RequireRole("Admin")]
    public class AuditLogsController(AppDbContext context) : ControllerBase
    {
        public class AuditLogQuery
        {
            /// <summary>Document or Security (account management)</summary>
            public string? Category { get; set; }
            /// <summary>Exact operation, e.g. Document.Upload, User.Update</summary>
            public string? Operation { get; set; }
            /// <summary>Who acted (user id)</summary>
            public string? UserId { get; set; }
            /// <summary>Text in the actor's e-mail, the resource name or id</summary>
            public string? Search { get; set; }
            public DateTime? From { get; set; }
            public DateTime? To { get; set; }
            public int? Page { get; set; }
            public int? PageSize { get; set; }
        }

        public class AuditLogDto
        {
            public string Id { get; set; } = string.Empty;
            public DateTime Timestamp { get; set; }
            public string UserId { get; set; } = string.Empty;
            public string? UserName { get; set; }
            public string? UserEmail { get; set; }
            public string? UserRole { get; set; }
            public string Operation { get; set; } = string.Empty;
            public string Category { get; set; } = string.Empty;
            public string ResourceType { get; set; } = string.Empty;
            public string ResourceId { get; set; } = string.Empty;
            public string? ResourceName { get; set; }
            public string Result { get; set; } = string.Empty;
            public string Severity { get; set; } = string.Empty;
            public string? ClientIpAddress { get; set; }
            public string? Metadata { get; set; }
        }

        [HttpGet]
        public async Task<ActionResult<PagedResultDto<AuditLogDto>>> Get([FromQuery] AuditLogQuery query)
        {
            var (page, pageSize) = PageRequest.Normalize(query.Page, query.PageSize);
            var rows = context.AuditLogs.AsNoTracking().AsQueryable();

            if (!PageRequest.IsAny(query.Category)) rows = rows.Where(a => a.Category == query.Category!.Trim());
            if (!PageRequest.IsAny(query.Operation)) rows = rows.Where(a => a.Operation == query.Operation!.Trim());
            if (!PageRequest.IsAny(query.UserId)) rows = rows.Where(a => a.UserId == query.UserId!.Trim());
            if (query.From is { } from) rows = rows.Where(a => a.Timestamp >= from.Date);
            if (query.To is { } to) rows = rows.Where(a => a.Timestamp < to.Date.AddDays(1));
            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var text = query.Search.Trim();
                rows = rows.Where(a => (a.UserEmail != null && a.UserEmail.Contains(text))
                    || (a.ResourceName != null && a.ResourceName.Contains(text))
                    || a.ResourceId == text);
            }

            var total = await rows.CountAsync();
            var items = await rows
                .OrderByDescending(a => a.Timestamp).ThenBy(a => a.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(a => new AuditLogDto
                {
                    Id = a.Id,
                    Timestamp = a.Timestamp,
                    UserId = a.UserId,
                    UserEmail = a.UserEmail,
                    UserRole = a.UserRole,
                    Operation = a.Operation,
                    Category = a.Category,
                    ResourceType = a.ResourceType,
                    ResourceId = a.ResourceId,
                    ResourceName = a.ResourceName,
                    Result = a.Result,
                    Severity = a.Severity,
                    ClientIpAddress = a.ClientIpAddress,
                    Metadata = a.Metadata,
                })
                .ToListAsync();

            // names of the actors on this page (the log keeps ids; e-mail is not always in the token)
            var actorIds = items.Select(i => i.UserId).Distinct().ToList();
            var names = await context.Users.AsNoTracking().Where(u => actorIds.Contains(u.Id))
                .Select(u => new { u.Id, u.FullName, u.Email }).ToDictionaryAsync(u => u.Id);
            foreach (var item in items)
            {
                if (names.TryGetValue(item.UserId, out var u))
                {
                    item.UserName = u.FullName;
                    item.UserEmail ??= u.Email;
                }
            }

            return Ok(new PagedResultDto<AuditLogDto> { Items = items, Total = total });
        }

        /// <summary>The operations present in the log, for the filter list.</summary>
        [HttpGet("operations")]
        public async Task<ActionResult<List<string>>> Operations() =>
            Ok(await context.AuditLogs.AsNoTracking().Select(a => a.Operation).Distinct().OrderBy(o => o).ToListAsync());
    }
}
