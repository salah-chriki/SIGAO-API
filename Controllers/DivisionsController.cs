using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(string id)
        {
            var division = await _divisionService.GetByIdAsync(id);
            return division == null ? NotFound() : Ok(division);
        }

        [HttpGet("direction/{directionId}")]
        public async Task<IActionResult> GetByDirection(string directionId)
        {
            var divisions = await _divisionService.GetByDirectionAsync(directionId);
            return Ok(divisions);
        }

        [HttpGet("abbreviation/{abbreviation}")]
        public async Task<IActionResult> GetByAbbreviation(string abbreviation)
        {
            var division = await _divisionService.GetByAbbreviationAsync(abbreviation);
            return division == null ? NotFound() : Ok(division);
        }

        [HttpGet("{id}/users")]
        public async Task<IActionResult> GetWithUsers(string id)
        {
            var division = await _divisionService.GetWithUsersAsync(id);
            if (division == null) return NotFound();
            // Members are listed only for a division in the caller's scope, as GET /api/users does (audit SEC-01b)
            if (User.FindFirst(ClaimTypes.Role)?.Value != "Admin"
                && !(await _divisionService.GetAllAsync(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "")).Any(d => d.Id == id))
            {
                return Forbid();
            }

            return Ok(division);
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
        }

        [HttpPut("{id}")]
        [RequireRole("Admin")]
        public async Task<IActionResult> Update(string id, Division division, [FromServices] sigao.api.Data.AppDbContext db)
        {
            try
            {
                // moving a division to another direction would leave its dossiers and users in the old one
                var currentDirection = await db.Divisions.Where(d => d.Id == id).Select(d => d.DirectionId).FirstOrDefaultAsync();
                if (currentDirection != null && division.DirectionId != currentDirection
                    && await sigao.api.Utilities.OrganisationUsage.DivisionInUseAsync(db, id) is { })
                {
                    return Conflict("Cette division est encore utilisée : elle ne peut pas changer de direction.");
                }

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
        }

        [HttpDelete("{id}")]
        [RequireRole("Admin")]
        public async Task<IActionResult> Delete(string id, [FromServices] sigao.api.Data.AppDbContext db)
        {
            try
            {
                // refused while dossiers, users, divisions or accesses still refer to it (Utilities/OrganisationUsage)
                if (await sigao.api.Utilities.OrganisationUsage.DivisionInUseAsync(db, id) is { } inUse) return Conflict(inUse);
                await _divisionService.DeleteAsync(id);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }
    }
}
