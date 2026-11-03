using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using sigao.api.Interfaces;
using sigao.api.Attributes;
using System.Security.Claims;

namespace sigao.api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DivisionsController : ControllerBase
    {
        private readonly IDivisionService _divisionService;

        public DivisionsController(IDivisionService divisionService)
        {
            _divisionService = divisionService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var currentUserRole = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
                var currentUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

                IEnumerable<Division> divisions;
                if (currentUserRole == "Admin")
                {
                    divisions = await _divisionService.GetAllAsync();
                }
                else
                {
                    divisions = await _divisionService.GetAllAsync(currentUserId ?? "");
                }

                return Ok(divisions);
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
                var division = await _divisionService.GetByIdAsync(id);
                return division == null ? NotFound() : Ok(division);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("direction/{directionId}")]
        public async Task<IActionResult> GetByDirection(string directionId)
        {
            try
            {
                var divisions = await _divisionService.GetByDirectionAsync(directionId);
                return Ok(divisions);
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
                var division = await _divisionService.GetByAbbreviationAsync(abbreviation);
                return division == null ? NotFound() : Ok(division);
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
                var division = await _divisionService.GetWithUsersAsync(id);
                if (division == null) return NotFound();
                // Members are listed only for a division in the caller's scope, as GET /api/users does (audit SEC-01b)
                if (User.FindFirst(ClaimTypes.Role)?.Value != "Admin"
                    && !(await _divisionService.GetAllAsync(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "")).Any(d => d.Id == id))
                    return Forbid();
                return Ok(division);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPost]
        [RequireRole("Admin")]
        public async Task<IActionResult> Create(Division division)
        {
            try
            {
                var created = await _divisionService.CreateAsync(division);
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
        public async Task<IActionResult> Update(string id, Division division)
        {
            try
            {
                await _divisionService.UpdateAsync(id, division);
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
                await _divisionService.DeleteAsync(id);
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
