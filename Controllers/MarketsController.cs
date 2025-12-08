using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using sigao.api.Interfaces;
using sigao.api.DTOs;

namespace sigao.api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class MarketsController : ControllerBase
    {
        private readonly IMarketService _marketService;
        private readonly ILogger<MarketsController> _logger;

        public MarketsController(IMarketService marketService, ILogger<MarketsController> logger)
        {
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
                var markets = await _marketService.GetMarketsForProjectAsync(projectId);
                var marketDtos = markets.Select(m => new MarketDto
                {
                    Id = m.Id,
                    Reference = m.Reference,
                    Stage = m.Stage,
                    CreatedAt = m.CreatedAt,
                    UpdatedAt = m.UpdatedAt,
                    Contract = m.Contract,
                    Lots = m.Lots.Select(l => new LotDto
                    {
                        Id = l.Id,
                        DaoId = l.DaoId,
                        LotNumber = l.LotNumber,
                        Title = l.Title,
                        Description = l.Description,
                        EstimatedBudget = l.EstimatedBudget,
                        AwardedBidId = l.AwardedBidId,
                        MarketId = l.MarketId
                    }).ToList()
                });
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
                var market = await _marketService.GetByIdAsync(id);
                if (market == null)
                {
                    return NotFound($"Market with ID {id} not found");
                }

                var dto = new MarketDto
                {
                    Id = market.Id,
                    Reference = market.Reference,
                    Stage = market.Stage,
                    CreatedAt = market.CreatedAt,
                    UpdatedAt = market.UpdatedAt,
                    Contract = market.Contract,
                    Lots = market.Lots.Select(l => new LotDto
                    {
                        Id = l.Id,
                        DaoId = l.DaoId,
                        LotNumber = l.LotNumber,
                        Title = l.Title,
                        Description = l.Description,
                        EstimatedBudget = l.EstimatedBudget,
                        AwardedBidId = l.AwardedBidId,
                        MarketId = l.MarketId
                    }).ToList()
                };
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
        [HttpPost("project/{projectId}/create")]
        public async Task<ActionResult<IEnumerable<MarketDto>>> CreateMarketsForProject(string projectId)
        {
            try
            {
                _logger.LogInformation("Creating markets for project {ProjectId}", projectId);
                var markets = await _marketService.CreateMarketsForProjectAsync(projectId);
                
                var marketDtos = markets.Select(m => new MarketDto
                {
                    Id = m.Id,
                    Reference = m.Reference,
                    Stage = m.Stage,
                    CreatedAt = m.CreatedAt,
                    UpdatedAt = m.UpdatedAt,
                    Contract = m.Contract,
                    Lots = m.Lots.Select(l => new LotDto
                    {
                        Id = l.Id,
                        DaoId = l.DaoId,
                        LotNumber = l.LotNumber,
                        Title = l.Title,
                        Description = l.Description,
                        EstimatedBudget = l.EstimatedBudget,
                        AwardedBidId = l.AwardedBidId,
                        MarketId = l.MarketId
                    }).ToList()
                });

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
