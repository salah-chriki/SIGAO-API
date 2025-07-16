using Microsoft.AspNetCore.Mvc;
using sigao.api.Interfaces;
using sigao.api.DTOs;

namespace sigao.api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProjectMastersController : ControllerBase
    {
        private readonly IProjectMasterService _projectMasterService;

        public ProjectMastersController(IProjectMasterService projectMasterService)
        {
            _projectMasterService = projectMasterService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var projectMasters = await _projectMasterService.GetAllAsync();
                return Ok(projectMasters);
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
                var projectMaster = await _projectMasterService.GetByIdAsync(id);
                return projectMaster == null ? NotFound() : Ok(projectMaster);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create(ProjectMaster projectMaster)
        {
            try
            {
                var created = await _projectMasterService.CreateAsync(projectMaster);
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

        [HttpPatch("{id}")]
        public async Task<IActionResult> Update(string id, ProjectMaster projectMaster)
        {
            try
            {
                await _projectMasterService.UpdateAsync(id, projectMaster);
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
                var projectMasters = await _projectMasterService.GetByDirectionAsync(directionId);
                return Ok(projectMasters);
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
                var projectMasters = await _projectMasterService.GetByDivisionAsync(divisionId);
                return Ok(projectMasters);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
    }
} 