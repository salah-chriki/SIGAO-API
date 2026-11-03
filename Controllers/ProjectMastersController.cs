using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using sigao.api.Interfaces;
using sigao.api.DTOs;
using sigao.api.Attributes;

namespace sigao.api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ProjectMastersController : ControllerBase
    {
        private readonly IProjectMasterService _projectMasterService;
        private readonly IDivisionService _divisionService;

        public ProjectMastersController(IProjectMasterService projectMasterService, IDivisionService divisionService)
        {
            _projectMasterService = projectMasterService;
            _divisionService = divisionService;
        }


        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                // Get current user role to determine access level
                var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                IEnumerable<ProjectMasterDto> projectMasterDtos;

                // If user is admin, get all project masters; otherwise, get project masters based on access
                if (currentUserRole == "Admin")
                {
                    projectMasterDtos = await _projectMasterService.GetAllAsync();
                }
                else
                {
                    projectMasterDtos = await _projectMasterService.GetAllAsync(currentUserId ?? "");
                }

                return Ok(projectMasterDtos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        // One filtered page of the list GetAll serves: the same scope for the same viewer, { items, total }
        [HttpGet("page")]
        public async Task<IActionResult> GetPage([FromQuery] ProjectMasterPageQuery query)
        {
            try
            {
                var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                return Ok(await _projectMasterService.GetPageAsync(
                    currentUserRole == "Admin" ? null : currentUserId ?? "", query));
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        // Admin sees every project master, anyone else the ones their access rows cover (as the list endpoints do);
        // 403 when it exists outside that scope, 404 when it does not exist (audit SEC-08 variant)
        private async Task<IActionResult?> DenyUnlessInScopeAsync(string id)
        {
            if (User.FindFirst(ClaimTypes.Role)?.Value == "Admin") return null;
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";
            if ((await _projectMasterService.GetAllAsync(userId)).Any(pm => pm.Id == id)) return null;
            return await _projectMasterService.GetByIdAsync(id) == null ? NotFound() : Forbid();
        }

        private async Task<bool> DivisionOutOfScopeAsync(string? divisionId)
        {
            if (string.IsNullOrEmpty(divisionId) || User.FindFirst(ClaimTypes.Role)?.Value == "Admin") return false;
            var divisions = await _divisionService.GetAllAsync(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "");
            return !divisions.Any(d => d.Id == divisionId);
        }

        private async Task<IEnumerable<ProjectMasterDto>> InScopeAsync(IEnumerable<ProjectMasterDto> items)
        {
            if (User.FindFirst(ClaimTypes.Role)?.Value == "Admin") return items;
            var visible = (await _projectMasterService.GetAllAsync(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? ""))
                .Select(pm => pm.Id).ToHashSet();
            return items.Where(pm => visible.Contains(pm.Id)).ToList();
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(string id)
        {
            try
            {
                if (await DenyUnlessInScopeAsync(id) is { } denied) return denied;
                var projectMasterDto = await _projectMasterService.GetByIdAsync(id);
                if (projectMasterDto == null)
                    return NotFound();
                return Ok(projectMasterDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPost]
        [RequireRole("ST")]
        public async Task<IActionResult> Create(ProjectMaster projectMaster)
        {
            try
            {
                // A master is created in a division the caller has access to, not in any division (audit)
                if (string.IsNullOrEmpty(projectMaster.DivisionId) && User.FindFirst(ClaimTypes.Role)?.Value != "Admin")
                    return BadRequest("A division is required");
                if (await DivisionOutOfScopeAsync(projectMaster.DivisionId)) return Forbid();
                var projectMasterDto = await _projectMasterService.CreateAsync(projectMaster);
                return CreatedAtAction(nameof(Get), new { id = projectMasterDto.Id }, projectMasterDto);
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

        [HttpPatch("{id}")]
        [RequireRole("ST")]
        public async Task<IActionResult> Update(string id, ProjectMaster projectMaster)
        {
            try
            {
                if (await DenyUnlessInScopeAsync(id) is { } denied) return denied;
                // nor may it be moved into a division outside their scope
                if (await DivisionOutOfScopeAsync(projectMaster.DivisionId)) return Forbid();
                await _projectMasterService.UpdateAsync(id, projectMaster);
                var projectMasterDto = await _projectMasterService.GetByIdAsync(id);
                if (projectMasterDto != null)
                {
                    return Ok(projectMasterDto);
                }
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
        [RequireRole("Admin")] // dropped in d24f867 (audit SEC-08)
        public async Task<IActionResult> Delete(string id)
        {
            try
            {
                await _projectMasterService.DeleteAsync(id);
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

        [HttpGet("direction/{directionId}")]
        public async Task<IActionResult> GetByDirection(string directionId)
        {
            try
            {
                var projectMasterDtos = await _projectMasterService.GetByDirectionAsync(directionId);
                return Ok(await InScopeAsync(projectMasterDtos));
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("division/{divisionId}")]
        public async Task<IActionResult> GetByDivision(string divisionId)
        {
            try
            {
                var projectMasterDtos = await _projectMasterService.GetByDivisionAsync(divisionId);
                return Ok(await InScopeAsync(projectMasterDtos));
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("summary")]
        [RequireRole("Admin")]
        public async Task<IActionResult> GetProjectMasterSummary()
        {
            try
            {
                var projectMasterSummary = await _projectMasterService.GetProjectMasterSummaryAsync();
                return Ok(projectMasterSummary);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
    }
}
