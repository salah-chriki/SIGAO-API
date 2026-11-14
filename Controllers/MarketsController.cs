using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sigao.api.Attributes;
using sigao.api.Interfaces;
using sigao.api.DTOs;
using sigao.api.Mappers;
using sigao.api.Utilities;

namespace sigao.api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class MarketsController : ControllerBase
    {
        private readonly IMarketService _marketService;
        private readonly IProjectService _projectService;
        private readonly ILogger<MarketsController> _logger;

        public MarketsController(IMarketService marketService, IProjectService projectService, ILogger<MarketsController> logger)
        {
            _projectService = projectService;
            _marketService = marketService;
            _logger = logger;
        }

        /// <summary>
        /// Get all markets for a specific project
        /// </summary>
        [HttpGet("project/{projectId}")]
        public async Task<ActionResult<IEnumerable<MarketDto>>> GetMarketsForProject(string projectId)
        {
            try
            {
                // Markets carry the awardee and the amounts: the project's scope applies (audit SEC-09)
                if (await this.DenyUnlessInScopeAsync(_projectService, projectId) is IActionResult denied) return (ActionResult)denied;
                var markets = await _marketService.GetMarketsForProjectAsync(projectId);
                var marketDtos = markets.Select(ProjectMapper.ToMarketDto);
                return Ok(marketDtos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting markets for project {ProjectId}", projectId);
                return StatusCode(500, "An error occurred while retrieving markets");
            }
        }

        /// <summary>
        /// Get a specific market by ID
        /// </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult<MarketDto>> GetById(string id)
        {
            try
            {
                if (await this.DenyUnlessInScopeAsync(_projectService, id) is IActionResult denied) return (ActionResult)denied;
                var market = await _marketService.GetByIdAsync(id);
                if (market == null)
                {
                    return NotFound($"Market with ID {id} not found");
                }

                var dto = ProjectMapper.ToMarketDto(market);
                return Ok(dto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting market {MarketId}", id);
                return StatusCode(500, "An error occurred while retrieving the market");
            }
        }

        /// <summary>
        /// Create markets for awarded lots in a project (conditional grouping by bidder)
        /// </summary>
        // Markets are created by the Service Marché at the award (WorkflowWriteGuard), not by any role in scope
        [RequireRole("SM", "Admin")]
        [HttpPost("project/{projectId}/create")]
        public async Task<ActionResult<IEnumerable<MarketDto>>> CreateMarketsForProject(string projectId)
        {
            try
            {
                _logger.LogInformation("Creating markets for project {ProjectId}", projectId);
                if (await this.DenyUnlessInScopeAsync(_projectService, projectId) is IActionResult denied) return (ActionResult)denied;
                var markets = await _marketService.CreateMarketsForProjectAsync(projectId);

                var marketDtos = markets.Select(ProjectMapper.ToMarketDto);

                return CreatedAtAction(nameof(GetMarketsForProject), new { projectId }, marketDtos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating markets for project {ProjectId}", projectId);
                return StatusCode(500, "An error occurred while creating markets");
            }
        }
    }
}

