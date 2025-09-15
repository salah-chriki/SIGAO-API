using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Models;

namespace sigao.api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ProjectsController : ControllerBase
    {
        private readonly IProjectService _projectService;
        private readonly ILogger<ProjectsController> _logger;

        public ProjectsController(
            IProjectService projectService,
            ILogger<ProjectsController> logger
        )
        {
            _projectService = projectService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                _logger.LogInformation("Retrieving all projects");
                var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                IEnumerable<ProjectDto> projects;
                if (currentUserRole == "Admin")
                {
                    projects = await _projectService.GetAllAsync();
                }
                else
                {
                    projects = await _projectService.GetAllAsync(currentUserId ?? "");
                }

                _logger.LogInformation("Retrieved {ProjectCount} projects", projects.Count());
                return Ok(projects);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving all projects");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("kpis")]
        public async Task<IActionResult> GetProjectsForKpis()
        {
            try
            {
                _logger.LogInformation("Retrieving all projects for KPIs");
                var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                IEnumerable<ProjectKpiDto> projectsForKpis;
                if (currentUserRole == "Admin")
                {
                    projectsForKpis = await _projectService.GetProjectsForKpis();
                }
                else
                {
                    projectsForKpis = await _projectService.GetProjectsForKpis(currentUserId ?? "");
                }

                _logger.LogInformation("Retrieved {ProjectCount} projects for KPIs", projectsForKpis.Count());
                return Ok(projectsForKpis);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving all projects for KPIs");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(string id)
        {
            try
            {
                _logger.LogInformation("Retrieving project with ID: {ProjectId}", id);
                var project = await _projectService.GetByIdAsync(id);

                if (project == null)
                {
                    _logger.LogWarning("Project with ID: {ProjectId} not found", id);
                    return NotFound();
                }

                _logger.LogInformation("Successfully retrieved project {ProjectId}", id);
                return Ok(project);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving project with ID: {ProjectId}", id);
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("{id}/details")]
        public async Task<IActionResult> GetWithDetails(string id)
        {
            try
            {
                var project = await _projectService.GetWithDetailsAsync(id);
                return project == null ? NotFound() : Ok(project);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("projectmaster/{projectMasterId}")]
        public async Task<IActionResult> GetByProjectMaster(string projectMasterId)
        {
            try
            {
                var projects = await _projectService.GetByProjectMasterAsync(projectMasterId);
                return Ok(projects);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("my-projects")]
        public async Task<IActionResult> GetMyProjects()
        {
            try
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(currentUserId))
                {
                    return BadRequest("Invalid user token");
                }

                var projects = await _projectService.GetByInitiatorAsync(currentUserId);
                return Ok(projects);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("initiator/{initiatorId}")]
        public async Task<IActionResult> GetByInitiator(string initiatorId)
        {
            try
            {
                var projects = await _projectService.GetByInitiatorAsync(initiatorId);
                return Ok(projects);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("stage/{stage}")]
        public async Task<IActionResult> GetByStage(string stage)
        {
            try
            {
                var projects = await _projectService.GetByStageAsync(stage);
                return Ok(projects);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("summary")]
        public async Task<IActionResult> GetProjectsSummary()
        {
            try
            {
                _logger.LogInformation("Retrieving projects summary");
                
                // Get current user role to determine access level
                var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                
                IEnumerable<ProjectSummaryDto> projectsSummary;
                
                // If user is admin, get all projects; otherwise, get projects based on access
                if (currentUserRole == "Admin")
                {
                    projectsSummary = await _projectService.GetProjectsSummaryAsync();
                }
                else
                {
                    projectsSummary = await _projectService.GetProjectsSummaryForUserAsync(currentUserId ?? "");
                }
                
                _logger.LogInformation(
                    "Retrieved projects summary for {ProjectCount} projects",
                    projectsSummary.Count()
                );
                return Ok(projectsSummary);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving projects summary");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("direction/{directionId}/dao-summary")]
        public async Task<IActionResult> GetDirectionDaoSummary(string directionId)
        {
            try
            {
                _logger.LogInformation(
                    "Retrieving DAO summary for direction: {DirectionId}",
                    directionId
                );
                var daoSummary = await _projectService.GetDirectionDaoSummaryAsync(directionId);
                _logger.LogInformation(
                    "Retrieved DAO summary for {ProjectCount} projects in direction {DirectionId}",
                    daoSummary.Count(),
                    directionId
                );
                return Ok(daoSummary);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error retrieving DAO summary for direction {DirectionId}",
                    directionId
                );
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("{id}/dao-detail")]
        public async Task<IActionResult> GetDaoDetailSummary(string id)
        {
            try
            {
                _logger.LogInformation(
                    "Retrieving DAO detail summary for project: {ProjectId}",
                    id
                );
                var daoDetail = await _projectService.GetDaoDetailSummaryAsync(id);

                if (daoDetail == null)
                {
                    _logger.LogWarning("Project with ID: {ProjectId} not found for DAO detail", id);
                    return NotFound();
                }

                _logger.LogInformation(
                    "Successfully retrieved DAO detail for project {ProjectId}",
                    id
                );
                return Ok(daoDetail);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving DAO detail for project {ProjectId}", id);
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("process-overview")]
        public async Task<IActionResult> GetProcessOverview(
            [FromQuery] string directionId,
            [FromQuery] string divisionId
        )
        {
            try
            {
                if (string.IsNullOrEmpty(directionId) || string.IsNullOrEmpty(divisionId))
                {
                    return BadRequest("DirectionId and DivisionId are required");
                }

                _logger.LogInformation(
                    "Retrieving process overview for direction: {DirectionId}, division: {DivisionId}",
                    directionId,
                    divisionId
                );
                var processOverview = await _projectService.GetProcessOverviewSummaryAsync(
                    directionId,
                    divisionId
                );
                _logger.LogInformation(
                    "Successfully retrieved process overview for direction {DirectionId}, division {DivisionId}",
                    directionId,
                    divisionId
                );
                return Ok(processOverview);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error retrieving process overview for direction {DirectionId}, division {DivisionId}",
                    directionId,
                    divisionId
                );
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create(Project project)
        {
            try
            {
                var created = await _projectService.CreateAsync(project);
                return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPatch("{id}")]
        public async Task<IActionResult> Update(string id, ProjectDto projectDto)
        {
            try
            {
                await _projectService.UpdateAsync(id, projectDto);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id)
        {
            try
            {
                await _projectService.DeleteAsync(id);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("recent-history")]
        public async Task<IActionResult> GetRecentHistory([FromQuery] int limit = 5)
        {
            try
            {
                _logger.LogInformation("Retrieving recent history");
                var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                IEnumerable<ProjectHistoryDto> history;
                if (currentUserRole == "Admin")
                {
                    history = await _projectService.GetRecentHistory(limit);
                }
                else
                {
                    history = await _projectService.GetRecentHistory(limit, currentUserId ?? "");
                }

                _logger.LogInformation("Retrieved {HistoryCount} history records", history.Count());
                return Ok(history);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [AllowAnonymous]
        [HttpGet("fix-direction-and-division-id")]
        public async Task<IActionResult> FixDirectionAndDivisionId()
        {
            try
            {
                await _projectService.FixDirectionAndDivisionIdAsync();
                return NoContent();
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
    }
}
