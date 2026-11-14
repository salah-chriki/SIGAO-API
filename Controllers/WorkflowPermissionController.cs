using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Utilities;

namespace sigao.api.Controllers
{
    /// <summary>
    /// Controller for workflow permission validation operations
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class WorkflowPermissionController : ControllerBase
    {
        private readonly IWorkflowPermissionService _workflowPermissionService;
        private readonly ILogger<WorkflowPermissionController> _logger;

        public WorkflowPermissionController(
            IWorkflowPermissionService workflowPermissionService,
            ILogger<WorkflowPermissionController> logger)
        {
            _workflowPermissionService = workflowPermissionService;
            _logger = logger;
        }

        /// <summary>
        /// Validates if a user can perform a document operation based on workflow context
        /// </summary>
        [HttpPost("validate-operation")]
        public async Task<IActionResult> ValidateDocumentOperation([FromBody] WorkflowPermissionRequest request)
        {
            try
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(currentUserId))
                {
                    return BadRequest(new { error = new { code = "INVALID_USER_TOKEN", message = "Invalid user token" } });
                }

                if (!ModelState.IsValid)
                {
                    return BadRequest(new { error = new { code = "VALIDATION_ERROR", message = "Invalid request data", details = ModelState } });
                }

                // The question is about the caller's own rights: answering it for any user id told anyone which
                // accounts are administrators (security audit R3-08). An Admin may still ask about someone else.
                var subject = User.IsAdmin() && !string.IsNullOrWhiteSpace(request.UserId) ? request.UserId : currentUserId;
                var result = await _workflowPermissionService.ValidateDocumentOperationAsync(
                    request.DocumentId,
                    subject,
                    request.Operation,
                    request.WorkflowStep);

                return Ok(new
                {
                    success = true,
                    data = result,
                    message = "Workflow permission validation completed"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating workflow permission");
                return StatusCode(500, new { error = new { code = "SERVER_ERROR", message = "Internal server error occurred" } });
            }
        }
    }
}
