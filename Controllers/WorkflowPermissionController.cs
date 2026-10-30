using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sigao.api.DTOs;
using sigao.api.Interfaces;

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

                var result = await _workflowPermissionService.ValidateDocumentOperationAsync(
                    request.DocumentId, 
                    request.UserId, 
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