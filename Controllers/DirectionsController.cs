using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using sigao.api.Interfaces;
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

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(string id)
        {
            var direction = await _directionService.GetByIdAsync(id);
            return direction == null ? NotFound() : Ok(direction);
        }

        [HttpGet("abbreviation/{abbreviation}")]
        public async Task<IActionResult> GetByAbbreviation(string abbreviation)
        {
            var direction = await _directionService.GetByAbbreviationAsync(abbreviation);
            return direction == null ? NotFound() : Ok(direction);
        }

        [HttpGet("{id}/divisions")]
        public async Task<IActionResult> GetWithDivisions(string id)
        {
            var direction = await _directionService.GetWithDivisionsAsync(id);
            return direction == null ? NotFound() : Ok(direction);
        }

        [HttpGet("{id}/users")]
        public async Task<IActionResult> GetWithUsers(string id)
        {
            var direction = await _directionService.GetWithUsersAsync(id);
            if (direction == null) return NotFound();
            // Members (names, e-mails, roles) only for a direction in the caller's scope, as divisions/{id}/users
            // does (audit SEC-01b; this twin was missed)
            if (User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value != "Admin"
                && !(await _directionService.GetAllAsync(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "")).Any(d => d.Id == id))
            {
                return Forbid();
            }
            return Ok(direction);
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
        }

        [HttpDelete("{id}")]
        [RequireRole("Admin")]
        public async Task<IActionResult> Delete(string id, [FromServices] sigao.api.Data.AppDbContext db)
        {
            try
            {
                // refused while dossiers, users, divisions or accesses still refer to it (Utilities/OrganisationUsage)
                if (await sigao.api.Utilities.OrganisationUsage.DirectionInUseAsync(db, id) is { } inUse) return Conflict(inUse);
                await _directionService.DeleteAsync(id);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }
    }
}
