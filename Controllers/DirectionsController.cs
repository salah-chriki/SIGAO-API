using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using sigao.api.Interfaces;
using sigao.api.DTOs;
using sigao.api.Models;
using sigao.api.Attributes;

namespace sigao.api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DirectionsController : ControllerBase
    {
        private readonly IDirectionService _directionService;

        public DirectionsController(IDirectionService directionService)
        {
            _directionService = directionService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var currentUserRole = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
                var currentUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

                IEnumerable<Direction> directions;
                if (currentUserRole == "Admin")
                {
                    directions = await _directionService.GetAllAsync();
                }
                else
                {
                    directions = await _directionService.GetAllAsync(currentUserId ?? "");
                }

                return Ok(directions);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(string id)
        {
            try
            {
                var direction = await _directionService.GetByIdAsync(id);
                return direction == null ? NotFound() : Ok(direction);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("abbreviation/{abbreviation}")]
        public async Task<IActionResult> GetByAbbreviation(string abbreviation)
        {
            try
            {
                var direction = await _directionService.GetByAbbreviationAsync(abbreviation);
                return direction == null ? NotFound() : Ok(direction);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("{id}/divisions")]
        public async Task<IActionResult> GetWithDivisions(string id)
        {
            try
            {
                var direction = await _directionService.GetWithDivisionsAsync(id);
                return direction == null ? NotFound() : Ok(direction);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("{id}/users")]
        public async Task<IActionResult> GetWithUsers(string id)
        {
            try
            {
                var direction = await _directionService.GetWithUsersAsync(id);
                return direction == null ? NotFound() : Ok(direction);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPost]
        [RequireRole("Admin")]
        public async Task<IActionResult> Create(Direction direction)
        {
            try
            {
                var created = await _directionService.CreateAsync(direction);
                return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPut("{id}")]
        [RequireRole("Admin")]
        public async Task<IActionResult> Update(string id, Direction direction)
        {
            try
            {
                await _directionService.UpdateAsync(id, direction);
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
        [RequireRole("Admin")]
        public async Task<IActionResult> Delete(string id)
        {
            try
            {
                await _directionService.DeleteAsync(id);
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
    }
} 