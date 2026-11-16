using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sigao.api.Interfaces;
using sigao.api.Services;
using sigao.api.Utilities;

namespace sigao.api.Controllers
{
    /// <summary>
    /// Per-version reviews (document versions, step 3): a decision on the current version of a piece, a missing piece,
    /// the editor's answer to a point, and a dossier's reviews. Every rule is in <see cref="DocumentReviewService"/>.
    /// </summary>
    [ApiController]
    [Route("api/documents")]
    [Authorize]
    public class DocumentReviewsController(
        IDocumentReviewService reviews,
        IDocumentRepository documents,
        IProjectService projects) : ControllerBase
    {
        private string? UserId => User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        private string? Role => User.FindFirst(ClaimTypes.Role)?.Value;

        /// <summary>Decide on the current version: approved, approved_with_reservations (≥ 1 réserve) or rejected (≥ 1 motif).</summary>
        [HttpPost("{documentId}/reviews")]
        public async Task<IActionResult> Decide(string documentId, [FromBody] ReviewRequest request)
        {
            var document = await documents.GetByIdAsync(documentId);
            if (document == null) return NotFound(Error("DOCUMENT_NOT_FOUND", "Document introuvable."));
            if (await this.DenyUnlessInScopeAsync(projects, document.DocumentableId) is { } denied) return denied;
            return await RunAsync(() => reviews.DecideAsync(documentId, UserId!, Role, request), created: true);
        }

        /// <summary>Declare a piece the dossier lacks (decision 3: a return names a rejected version or a missing piece).</summary>
        [HttpPost("dao/{projectId}/missing-pieces")]
        public async Task<IActionResult> ReportMissing(string projectId, [FromBody] MissingPieceRequest request)
        {
            if (await this.DenyUnlessInScopeAsync(projects, projectId) is { } denied) return denied;
            return await RunAsync(() => reviews.ReportMissingAsync(projectId, UserId!, Role, request), created: true);
        }

        /// <summary>The editor's answer to a motif, réserve or missing piece, once the next version (or the piece) is in.</summary>
        [HttpPost("findings/{findingId}/answer")]
        public async Task<IActionResult> Answer(string findingId, [FromBody] AnswerRequest request)
        {
            var projectId = await reviews.ProjectOfFindingAsync(findingId);
            if (projectId == null) return NotFound(Error("FINDING_NOT_FOUND", "Point introuvable."));
            if (await this.DenyUnlessInScopeAsync(projects, projectId) is { } denied) return denied;
            return await RunAsync(() => reviews.AnswerAsync(findingId, UserId!, Role, request));
        }

        /// <summary>A dossier's reviews: each piece's state at the current stage, every decision and every point.</summary>
        [HttpGet("dao/{projectId}/reviews")]
        public async Task<IActionResult> Dossier(string projectId)
        {
            if (await this.DenyUnlessInScopeAsync(projects, projectId) is { } denied) return denied;
            return await RunAsync(() => reviews.DossierAsync(projectId));
        }

        private async Task<IActionResult> RunAsync(Func<Task<object>> action, bool created = false)
        {
            if (string.IsNullOrEmpty(UserId)) return BadRequest(Error("INVALID_USER_TOKEN", "Invalid user token"));
            try
            {
                var data = await action();
                return created ? StatusCode(201, new { success = true, data }) : Ok(new { success = true, data });
            }
            catch (ReviewRefusedException ex)
            {
                return StatusCode(ex.Status, Error(ex.Code, ex.Message));
            }
        }

        private static object Error(string code, string message) => new { error = new { code, message } };
    }
}
