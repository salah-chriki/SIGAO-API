using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sigao.api.Attributes;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Mappers;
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
        private readonly IUserService _userService;
        private readonly ILogger<ProjectsController> _logger;
        private readonly IWebHostEnvironment _environment;
        private readonly IConfiguration _configuration;

        public ProjectsController(
            IProjectService projectService,
            IUserService userService,
            ILogger<ProjectsController> logger,
            IWebHostEnvironment environment,
            IConfiguration configuration
        )
        {
            _projectService = projectService;
            _userService = userService;
            _logger = logger;
            _environment = environment;
            _configuration = configuration;
        }

        // The same scope the list endpoints apply: Admin sees everything, anyone else only the projects their
        // direction/division access rows cover. Null means unrestricted.
        private string? ScopeUserId() =>
            User.FindFirst(ClaimTypes.Role)?.Value == "Admin" ? null : User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";

        // Null when the caller may use the project; otherwise the answer to give: 403 when it exists outside their
        // scope (as GET {id}/full does), 404 when it does not exist.
        private async Task<IActionResult?> DenyUnlessInScopeAsync(string id)
        {
            var scope = ScopeUserId();
            if (scope == null || (await _projectService.GetAccessibleProjectIdsAsync(scope)).Contains(id))
                return null;
            return await _projectService.ExistsAsync(id) ? Forbid() : NotFound($"Project with id {id} not found");
        }

        private async Task<IEnumerable<T>> InScopeAsync<T>(IEnumerable<T> items, Func<T, string> idOf)
        {
            var scope = ScopeUserId();
            if (scope == null) return items;
            var accessible = await _projectService.GetAccessibleProjectIdsAsync(scope);
            return items.Where(i => accessible.Contains(idOf(i))).ToList();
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
                return StatusCode(500, "Internal server error");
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
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(string id)
        {
            try
            {
                if (await DenyUnlessInScopeAsync(id) is { } denied) return denied;
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogInformation("[User: {UserId}] Retrieving project with ID: {ProjectId}", currentUserId, id);
                var project = await _projectService.GetByIdAsync(id);

                if (project == null)
                {
                    _logger.LogWarning("[User: {UserId}] Project with ID: {ProjectId} not found", currentUserId, id);
                    return NotFound();
                }

                _logger.LogInformation("[User: {UserId}] Successfully retrieved project {ProjectId}", currentUserId, id);
                return Ok(project);
            }
            catch (Exception ex)
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogError(ex, "[User: {UserId}] Error retrieving project with ID: {ProjectId}", currentUserId, id);
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpGet("{id}/details")]
        public async Task<IActionResult> GetWithDetails(string id)
        {
            try
            {
                if (await DenyUnlessInScopeAsync(id) is { } denied) return denied;
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                var project = await _projectService.GetWithDetailsAsync(id);
                if (project == null)
                {
                    _logger.LogWarning("[User: {UserId}] Project with ID: {ProjectId} not found for details", currentUserId, id);
                    return NotFound();
                }
                _logger.LogInformation("[User: {UserId}] Successfully retrieved project details for {ProjectId}", currentUserId, id);
                return Ok(project);
            }
            catch (Exception ex)
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogError(ex, "[User: {UserId}] Error retrieving project details with ID: {ProjectId}", currentUserId, id);
                return StatusCode(500, "Internal server error");
            }
        }

        // The detail page's project (perf/adr/0002 step 3): the same ProjectDto as this project's element of GET /projects,
        // for the same user, instead of the whole list. 403 when the project exists but is outside the user's scope.
        [HttpGet("{id}/full")]
        public async Task<IActionResult> GetInListScope(string id)
        {
            try
            {
                var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var project = await _projectService.GetInListScopeAsync(id, currentUserRole == "Admin" ? null : currentUserId ?? "");
                if (project != null)
                    return Ok(project);
                return await _projectService.ExistsAsync(id) ? Forbid() : NotFound();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving project {ProjectId} for the detail page", id);
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpGet("projectmaster/{projectMasterId}")]
        public async Task<IActionResult> GetByProjectMaster(string projectMasterId)
        {
            try
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogInformation("[User: {UserId}] Retrieving projects for project master: {ProjectMasterId}", currentUserId, projectMasterId);
                var projects = await InScopeAsync(await _projectService.GetByProjectMasterAsync(projectMasterId), p => p.Id);
                _logger.LogInformation("[User: {UserId}] Retrieved {ProjectCount} projects for project master: {ProjectMasterId}", currentUserId, projects.Count(), projectMasterId);
                return Ok(projects);
            }
            catch (Exception ex)
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogError(ex, "[User: {UserId}] Error retrieving projects for project master: {ProjectMasterId}", currentUserId, projectMasterId);
                return StatusCode(500, "Internal server error");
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
                    _logger.LogWarning("[User: anonymous] Invalid user token for my-projects endpoint");
                    return BadRequest("Invalid user token");
                }

                _logger.LogInformation("[User: {UserId}] Retrieving my projects", currentUserId);
                var projects = await _projectService.GetByInitiatorAsync(currentUserId);
                _logger.LogInformation("[User: {UserId}] Retrieved {ProjectCount} my projects", currentUserId, projects.Count());
                return Ok(projects);
            }
            catch (Exception ex)
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogError(ex, "[User: {UserId}] Error retrieving my projects", currentUserId);
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpGet("initiator/{initiatorId}")]
        public async Task<IActionResult> GetByInitiator(string initiatorId)
        {
            try
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogInformation("[User: {UserId}] Retrieving projects for initiator: {InitiatorId}", currentUserId, initiatorId);
                var projects = await InScopeAsync(await _projectService.GetByInitiatorAsync(initiatorId), p => p.Id);
                _logger.LogInformation("[User: {UserId}] Retrieved {ProjectCount} projects for initiator: {InitiatorId}", currentUserId, projects.Count(), initiatorId);
                return Ok(projects);
            }
            catch (Exception ex)
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogError(ex, "[User: {UserId}] Error retrieving projects for initiator: {InitiatorId}", currentUserId, initiatorId);
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpGet("stage/{stage}")]
        public async Task<IActionResult> GetByStage(string stage)
        {
            try
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogInformation("[User: {UserId}] Retrieving projects for stage: {Stage}", currentUserId, stage);
                var projects = await InScopeAsync(await _projectService.GetByStageAsync(stage), p => p.Id);
                _logger.LogInformation("[User: {UserId}] Retrieved {ProjectCount} projects for stage: {Stage}", currentUserId, projects.Count(), stage);
                return Ok(projects);
            }
            catch (Exception ex)
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogError(ex, "[User: {UserId}] Error retrieving projects for stage: {Stage}", currentUserId, stage);
                return StatusCode(500, "Internal server error");
            }
        }

        // Without query parameters: the full list, unchanged. With any of them: { items, total }, filtered and
        // paged on the server the way the /daos page filters (perf/adr/0002, perf/contract/README.md).
        [HttpGet("summary")]
        public async Task<IActionResult> GetProjectsSummary([FromQuery] ProjectSummaryQuery query)
        {
            try
            {
                _logger.LogInformation("Retrieving projects summary");

                // Get current user role to determine access level
                var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (!query.IsEmpty)
                {
                    return Ok(await _projectService.GetProjectsSummaryPageAsync(
                        currentUserRole == "Admin" ? null : currentUserId ?? "", query));
                }

                IEnumerable<ProjectSummaryDto> projectsSummary;

                // If user is admin, get all projects; otherwise, get projects based on access
                if (currentUserRole == "Admin")
                {
                    projectsSummary = await _projectService.GetProjectsSummaryAsync();
                }
                else
                {
                    projectsSummary = await _projectService.GetProjectsSummaryAsync(currentUserId ?? "");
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
                return StatusCode(500, "Internal server error");
            }
        }

        // Values present in the user's summary, for the /daos filter dropdowns (perf/adr/0002)
        [HttpGet("summary/facets")]
        public async Task<IActionResult> GetProjectsSummaryFacets()
        {
            try
            {
                var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                return Ok(await _projectService.GetProjectsSummaryFacetsAsync(
                    currentUserRole == "Admin" ? null : currentUserId ?? ""));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving projects summary facets");
                return StatusCode(500, "Internal server error");
            }
        }

        // Projects that can need an action, with only what the Admin dashboard's pending-actions widget reads
        // (perf/adr/0002 step 2): replaces the full project list on that dashboard
        [HttpGet("pending-action-projects")]
        public async Task<IActionResult> GetPendingActionProjects()
        {
            try
            {
                var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                return Ok(await _projectService.GetPendingActionProjectsAsync(
                    currentUserRole == "Admin" ? null : currentUserId ?? ""));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving pending-action projects");
                return StatusCode(500, "Internal server error");
            }
        }

        // Every project in the user's scope with only what the role dashboards and the task inbox read
        // (perf/adr/0002 step 4): replaces the full project list on those dashboards
        [HttpGet("dashboard-projects")]
        public async Task<IActionResult> GetDashboardProjects()
        {
            try
            {
                var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                return Ok(await _projectService.GetDashboardProjectsAsync(
                    currentUserRole == "Admin" ? null : currentUserId ?? ""));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving dashboard projects");
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpGet("direction/{directionId}/dao-summary")]
        public async Task<IActionResult> GetDirectionDaoSummary(string directionId)
        {
            try
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogInformation(
                    "[User: {UserId}] Retrieving DAO summary for direction: {DirectionId}",
                    currentUserId,
                    directionId
                );
                var daoSummary = (await InScopeAsync(await _projectService.GetDirectionDaoSummaryAsync(directionId), p => p.Id)).ToList();
                _logger.LogInformation(
                    "[User: {UserId}] Retrieved DAO summary for {ProjectCount} projects in direction {DirectionId}",
                    currentUserId,
                    daoSummary.Count(),
                    directionId
                );
                return Ok(daoSummary);
            }
            catch (Exception ex)
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogError(
                    ex,
                    "[User: {UserId}] Error retrieving DAO summary for direction {DirectionId}",
                    currentUserId,
                    directionId
                );
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpGet("{id}/dao-detail")]
        public async Task<IActionResult> GetDaoDetailSummary(string id)
        {
            try
            {
                if (await DenyUnlessInScopeAsync(id) is { } denied) return denied;
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogInformation(
                    "[User: {UserId}] Retrieving DAO detail summary for project: {ProjectId}",
                    currentUserId,
                    id
                );
                var daoDetail = await _projectService.GetDaoDetailSummaryAsync(id);

                if (daoDetail == null)
                {
                    _logger.LogWarning("[User: {UserId}] Project with ID: {ProjectId} not found for DAO detail", currentUserId, id);
                    return NotFound();
                }

                _logger.LogInformation(
                    "[User: {UserId}] Successfully retrieved DAO detail for project {ProjectId}",
                    currentUserId,
                    id
                );
                return Ok(daoDetail);
            }
            catch (Exception ex)
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogError(ex, "[User: {UserId}] Error retrieving DAO detail for project {ProjectId}", currentUserId, id);
                return StatusCode(500, "Internal server error");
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

                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogInformation(
                    "[User: {UserId}] Retrieving process overview for direction: {DirectionId}, division: {DivisionId}",
                    currentUserId,
                    directionId,
                    divisionId
                );
                var processOverview = await _projectService.GetProcessOverviewSummaryAsync(
                    directionId,
                    divisionId,
                    ScopeUserId()
                );
                _logger.LogInformation(
                    "[User: {UserId}] Successfully retrieved process overview for direction {DirectionId}, division {DivisionId}",
                    currentUserId,
                    directionId,
                    divisionId
                );
                return Ok(processOverview);
            }
            catch (Exception ex)
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogError(
                    ex,
                    "[User: {UserId}] Error retrieving process overview for direction {DirectionId}, division {DivisionId}",
                    currentUserId,
                    directionId,
                    divisionId
                );
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateProjectDto createDto)
        {
            try
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogInformation("[User: {UserId}] Creating new project", currentUserId);

                var project = ProjectMapper.FromCreateDto(createDto);
                AuthorCreationHistory(project, currentUserId);
                var created = await _projectService.CreateAsync(project);

                _logger.LogInformation("[User: {UserId}] Successfully created project {ProjectId}", currentUserId, created.Id);
                return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
            }
            catch (ArgumentException ex)
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogWarning("[User: {UserId}] Validation error creating project: {ErrorMessage}", currentUserId, ex.Message);
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogError(ex, "[User: {UserId}] Error creating project", currentUserId);
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpPost("with-documents")]
        public async Task<IActionResult> CreateWithDocuments([FromForm] CreateProjectWithDocumentsRequest request)
        {
            try
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogInformation("[User: {UserId}] Creating project with documents. Document count: {DocumentCount}",
                    currentUserId, request.Documents?.Count ?? 0);

                // Validate the request
                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("[User: {UserId}] Invalid model state for project creation with documents", currentUserId);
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
                        _logger.LogWarning("[User: {UserId}] Failed to deserialize project data", currentUserId);
                        return BadRequest("Invalid project data format");
                    }
                }
                catch (JsonException ex)
                {
                    _logger.LogWarning(ex, "[User: {UserId}] Failed to parse project JSON data", currentUserId);
                    return BadRequest("Invalid JSON format in project data");
                }

                // Validate document categories if provided
                if (request.Documents != null && request.Documents.Count > 0)
                {
                    if (request.DocumentCategories != null && request.DocumentCategories.Length != request.Documents.Count)
                    {
                        return BadRequest($"The number of document categories ({request.DocumentCategories.Length}) must match the number of documents ({request.Documents.Count})");
                    }

                    for (int i = 0; i < request.Documents.Count; i++)
                    {
                        var file = request.Documents[i];

                        // Validate file
                        if (file == null || file.Length == 0)
                        {
                            _logger.LogWarning("[User: {UserId}] Empty file found at index {Index}", currentUserId, i);
                            return BadRequest($"File at index {i} is empty or null");
                        }

                        // Validate category if provided
                        if (request.DocumentCategories != null && i < request.DocumentCategories.Length)
                        {
                            var categoryString = request.DocumentCategories[i];

                            // Log the exact category string for debugging
                            _logger.LogInformation("[User: {UserId}] Received category string: '{Category}' (Length: {Length}) at index {Index}",
                                currentUserId, categoryString,
                                categoryString?.Length ?? 0,
                                i);

                            if (!DocumentCategoryValidator.TryParseCategory(categoryString, out _))
                            {
                                var validCategories = DocumentCategoryValidator.GetValidCategoryNames();
                                _logger.LogWarning("[User: {UserId}] Invalid document category: '{Category}' at index {Index}. Valid categories: {ValidCategories}",
                                    currentUserId, categoryString, i, string.Join(", ", validCategories));
                                return BadRequest($"Invalid document category '{categoryString}' at index {i}. Valid categories: {string.Join(", ", validCategories)}");
                            }
                        }
                    }
                }

                // Create project with documents using file storage integration
                AuthorCreationHistory(project, currentUserId);
                var createdProject = await _projectService.CreateWithDocumentsAsync(project, request.Documents ?? new FormFileCollection(), request.DocumentCategories);

                _logger.LogInformation("[User: {UserId}] Successfully created project {ProjectId} with {DocumentCount} documents",
                    currentUserId, createdProject.Id, request.Documents?.Count ?? 0);

                return CreatedAtAction(nameof(Get), new { id = createdProject.Id }, createdProject);
            }
            catch (ArgumentException ex)
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogWarning(ex, "[User: {UserId}] Validation error creating project with documents", currentUserId);
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogWarning(ex, "[User: {UserId}] Invalid operation creating project with documents", currentUserId);
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogError(ex, "[User: {UserId}] Error creating project with documents", currentUserId);
                return StatusCode(500, "Internal server error");
            }
        }

        // Creation history is authored by the server too (audit R16): signed-in user, server clock, no future date
        private static void AuthorCreationHistory(Project project, string currentUserId)
        {
            var now = DateTime.UtcNow;
            foreach (var entry in project.History)
            {
                entry.UserId = currentUserId;
                entry.Timestamp = now;
                if (entry.ActionDate == default) entry.ActionDate = now;
                sigao.api.Services.ProjectHistoryService.ValidateActionDate(entry.ActionDate, null);
            }
        }

        // Is a DAO / market reference free? Lets the reference dialogs warn before the user confirms (audit R17)
        [HttpGet("reference-check")]
        public async Task<IActionResult> CheckReference([FromQuery] string kind, [FromQuery] string reference, [FromQuery] string? excludeId)
        {
            if (string.IsNullOrWhiteSpace(reference) || (kind != "dao" && kind != "market"))
                return BadRequest("kind (dao|market) and reference are required");
            return Ok(await _projectService.CheckReferenceAsync(kind, reference, excludeId));
        }

        [HttpPatch("{id}")]
        public async Task<IActionResult> Update(string id, ProjectDto projectDto)
        {
            try
            {
                if (await DenyUnlessInScopeAsync(id) is { } denied) return denied;
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogInformation("[User: {UserId}] Updating project {ProjectId}", currentUserId, id);
                await _projectService.UpdateAsync(id, projectDto, User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                _logger.LogInformation("[User: {UserId}] Successfully updated project {ProjectId}", currentUserId, id);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogWarning("[User: {UserId}] Project {ProjectId} not found for update", currentUserId, id);
                return NotFound(ex.Message);
            }
            catch (sigao.api.Exceptions.ReferenceConflictException ex)
            {
                return Conflict(ex.Message);
            }
            catch (sigao.api.Services.WorkflowPermissionException ex)
            {
                return StatusCode(403, new { error = new { code = "WORKFLOW_PERMISSION_DENIED", message = ex.Message } });
            }
            catch (sigao.api.Services.DossierGateException ex)
            {
                return Conflict(new { error = new { code = ex.Code, message = ex.Message, items = ex.Items } });
            }
            catch (ArgumentException ex)
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogWarning("[User: {UserId}] Validation error updating project {ProjectId}: {ErrorMessage}", currentUserId, id, ex.Message);
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogError(ex, "[User: {UserId}] Error updating project {ProjectId}", currentUserId, id);
                return StatusCode(500, "Internal server error");
            }
        }

        // Admin only: deleting removes the project with its lots, bids, markets, history and documents
        [RequireRole("Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id)
        {
            try
            {
                if (await DenyUnlessInScopeAsync(id) is { } denied) return denied;
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogInformation("[User: {UserId}] Deleting project {ProjectId}", currentUserId, id);
                await _projectService.DeleteAsync(id);
                _logger.LogInformation("[User: {UserId}] Successfully deleted project {ProjectId}", currentUserId, id);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogWarning("[User: {UserId}] Project {ProjectId} not found for deletion", currentUserId, id);
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogError(ex, "[User: {UserId}] Error deleting project {ProjectId}", currentUserId, id);
                return StatusCode(500, "Internal server error");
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
                _logger.LogError(ex, "Error retrieving recent history");
                return StatusCode(500, "Internal server error");
            }
        }

        // DEV-ONLY: delete all history entries a project accumulated at a given stage.
        // Used by the frontend "Étape précédente" step-back so a reverted stage leaves
        // no trace in history. Gated to the Development environment.
        // Also requires an administrator and DevTools:AllowHistoryDelete=true, so a server that happens to run with
        // the Development environment does not expose history deletion to every signed-in user.
        [HttpDelete("{id}/history")]
        [RequireRole("Admin")]
        public async Task<IActionResult> DeleteHistoryForStage(string id, [FromQuery] string stage)
        {
            if (!_environment.IsDevelopment() || !_configuration.GetValue<bool>("DevTools:AllowHistoryDelete"))
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(stage))
            {
                return BadRequest("A 'stage' query parameter is required.");
            }

            try
            {
                if (await DenyUnlessInScopeAsync(id) is { } denied) return denied;
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogInformation("[User: {UserId}] [DEV] Deleting history for project {ProjectId} at stage {Stage}",
                    currentUserId, id, stage);
                var deleted = await _projectService.DeleteHistoryForStage(id, stage);
                return Ok(new { deleted });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[DEV] Error deleting history for project {ProjectId} at stage {Stage}", id, stage);
                return StatusCode(500, "Internal server error");
            }
        }

        // One-off data repair: administrators only, and a POST because it writes
        [RequireRole("Admin")]
        [HttpPost("fix-direction-and-division-id")]
        public async Task<IActionResult> FixDirectionAndDivisionId()
        {
            try
            {
                await _projectService.FixDirectionAndDivisionIdAsync();
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fixing project direction and division ids");
                return StatusCode(500, "Internal server error");
            }
        }

        [HttpGet("{projectId}/access")]
        public async Task<IActionResult> GetUsersWithAccessToProject(string projectId)
        {
            try
            {
                if (await DenyUnlessInScopeAsync(projectId) is { } denied) return denied;
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogInformation("[User: {UserId}] Retrieving users with access to project {ProjectId}", currentUserId, projectId);

                var users = await _userService.GetUsersWithAccessToProjectAsync(projectId);

                _logger.LogInformation("[User: {UserId}] Retrieved {UserCount} users with access to project {ProjectId}", currentUserId, users.Count(), projectId);

                return Ok(users);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid argument when retrieving users with access to project {ProjectId}", projectId);
                return BadRequest(ex.Message);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Project not found when retrieving users with access to project {ProjectId}", projectId);
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                _logger.LogError(ex, "[User: {UserId}] Error retrieving users with access to project {ProjectId}", currentUserId, projectId);
                return StatusCode(500, "Internal server error");
            }
        }
    }
}
