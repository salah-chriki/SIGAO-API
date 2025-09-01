using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Serilog;
using sigao.api.Attributes;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Models;
using sigao.api.Utilities;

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
                var projects = await _projectService.GetAllAsync();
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
                var projectsForKpis = await _projectService.GetProjectsForKpis();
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

        [HttpGet("admin-summary")]
        public async Task<IActionResult> GetAdminSummary()
        {
            try
            {
                _logger.LogInformation("Retrieving admin summary for all projects");
                var adminSummary = await _projectService.GetAdminSummaryAsync();
                _logger.LogInformation(
                    "Retrieved admin summary for {ProjectCount} projects",
                    adminSummary.Count()
                );
                return Ok(adminSummary);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving admin summary for projects");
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

        [HttpPost("with-documents")]
        public async Task<IActionResult> CreateWithDocuments([FromForm] CreateProjectWithDocumentsRequest request)
        {
            try
            {
                _logger.LogInformation("Creating project with documents. Document count: {DocumentCount}", 
                    request.Documents?.Count ?? 0);

                // Validate the request
                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("Invalid model state for project creation with documents");
                    return BadRequest(ModelState);
                }

                // Parse project data from JSON
                Project? project;
                try
                {
                    project = JsonSerializer.Deserialize<Project>(request.ProjectData, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true,
                        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
                    });

                    if (project == null)
                    {
                        _logger.LogWarning("Failed to deserialize project data");
                        return BadRequest("Invalid project data format");
                    }
                }
                catch (JsonException ex)
                {
                    _logger.LogWarning(ex, "Failed to parse project JSON data");
                    return BadRequest("Invalid JSON format in project data");
                }

                // Validate document categories if provided
                if (request.Documents != null && request.Documents.Count > 0)
                {
                    for (int i = 0; i < request.Documents.Count; i++)
                    {
                        var file = request.Documents[i];
                        
                        // Validate file
                        if (file == null || file.Length == 0)
                        {
                            _logger.LogWarning("Empty file found at index {Index}", i);
                            return BadRequest($"File at index {i} is empty or null");
                        }

                        // Validate category if provided
                        if (request.DocumentCategories != null && i < request.DocumentCategories.Length)
                        {
                            var categoryString = request.DocumentCategories[i];
                            
                            // Log the exact category string for debugging
                            _logger.LogInformation("Received category string: '{Category}' (Length: {Length}) at index {Index}", 
                                categoryString, 
                                categoryString?.Length ?? 0, 
                                i);
                            
                            if (!DocumentCategoryValidator.TryParseCategory(categoryString, out _))
                            {
                                var validCategories = DocumentCategoryValidator.GetValidCategoryNames();
                                _logger.LogWarning("Invalid document category: '{Category}' at index {Index}. Valid categories: {ValidCategories}", 
                                    categoryString, i, string.Join(", ", validCategories));
                                return BadRequest($"Invalid document category '{categoryString}' at index {i}. Valid categories: {string.Join(", ", validCategories)}");
                            }
                        }
                    }
                }

                // Create project with documents using file storage integration
                var createdProject = await _projectService.CreateWithDocumentsAsync(project, request.Documents ?? new FormFileCollection(), request.DocumentCategories);
                
                _logger.LogInformation("Successfully created project {ProjectId} with {DocumentCount} documents", 
                    createdProject.Id, request.Documents?.Count ?? 0);

                return CreatedAtAction(nameof(Get), new { id = createdProject.Id }, createdProject);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Validation error creating project with documents");
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Invalid operation creating project with documents");
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating project with documents");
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
                var history = await _projectService.GetRecentHistory(limit);
                _logger.LogInformation("Retrieved {HistoryCount} history records", history.Count());
                return Ok(history);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
    }
}
