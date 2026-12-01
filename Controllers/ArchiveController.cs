using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sigao.api.Attributes;
using sigao.api.Interfaces;
using sigao.api.Services;
using sigao.api.Utilities;

namespace sigao.api.Controllers
{
    /// <summary>
    /// A dossier's archive (document versions, step 4): read-only view, the frozen manifest as a file, a check that every
    /// file and the manifest are unchanged, any version's file (withdrawn documents included), and the legal hold.
    /// </summary>
    [ApiController]
    [Route("api/archive")]
    [Authorize]
    public class ArchiveController(IDossierArchiveService archive, IProjectService projects) : ControllerBase
    {
        public sealed record LegalHoldRequest(bool Hold, string? Reason);

        [HttpGet("{projectId}")]
        public async Task<IActionResult> View(string projectId)
        {
            if (await this.DenyUnlessInScopeAsync(projects, projectId) is { } denied) return denied;
            return Ok(new { success = true, data = await archive.ViewAsync(projectId) });
        }

        /// <summary>The manifest exactly as frozen: its SHA-256 is the one the view shows.</summary>
        [HttpGet("{projectId}/manifest")]
        public async Task<IActionResult> Manifest(string projectId)
        {
            if (await this.DenyUnlessInScopeAsync(projects, projectId) is { } denied) return denied;
            var file = await archive.ManifestFileAsync(projectId);
            if (file == null) return NotArchived();
            Response.Headers["Cache-Control"] = "private, no-store";
            return File(file.Value.Content, "application/json", file.Value.FileName);
        }

        [HttpGet("{projectId}/verify")]
        public async Task<IActionResult> Verify(string projectId)
        {
            if (await this.DenyUnlessInScopeAsync(projects, projectId) is { } denied) return denied;
            if (!await archive.IsArchivedAsync(projectId)) return NotArchived();
            return Ok(new { success = true, data = await archive.VerifyAsync(projectId) });
        }

        [HttpGet("{projectId}/documents/{documentId}/versions/{number:int}/download")]
        public async Task<IActionResult> DownloadVersion(string projectId, string documentId, int number, [FromQuery] bool preview = false)
        {
            if (await this.DenyUnlessInScopeAsync(projects, projectId) is { } denied) return denied;
            var opened = await archive.OpenVersionAsync(projectId, documentId, number);
            if (opened == null)
                return NotFound(new { error = new { code = "FILE_NOT_FOUND", message = "Cette version ou son fichier est introuvable." } });
            var (stream, contentType, fileName, length, sha) = opened.Value;
            Response.Headers["Cache-Control"] = "private, no-store";
            Response.Headers["Content-Security-Policy"] = "default-src 'none'; img-src 'self' data:; style-src 'unsafe-inline'; sandbox";
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            Response.Headers["Content-Length"] = length.ToString(CultureInfo.InvariantCulture);
            if (sha != null) Response.Headers["ETag"] = $"\"{sha}\"";
            return preview ? File(stream, contentType) : File(stream, contentType, fileName);
        }

        /// <summary>Sets or lifts the legal hold, with a reason (administrators only).</summary>
        [HttpPut("{projectId}/legal-hold")]
        [RequireRole("Admin")]
        public async Task<IActionResult> LegalHold(string projectId, [FromBody] LegalHoldRequest request)
        {
            if (await this.DenyUnlessInScopeAsync(projects, projectId) is { } denied) return denied;
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return BadRequest(new { error = new { code = "INVALID_USER_TOKEN", message = "Invalid user token" } });
            if (!await archive.IsArchivedAsync(projectId)) return NotArchived();
            try
            {
                return Ok(new { success = true, data = await archive.SetLegalHoldAsync(projectId, userId, request.Hold, request.Reason) });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { error = new { code = "VALIDATION_ERROR", message = ex.Message } });
            }
        }

        private NotFoundObjectResult NotArchived() =>
            NotFound(new { error = new { code = "NOT_ARCHIVED", message = "Ce dossier n'est pas encore archivé." } });
    }
}
