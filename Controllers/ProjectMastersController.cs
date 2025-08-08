using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using sigao.api.Interfaces;
using sigao.api.DTOs;
using sigao.api.Mappers;
using sigao.api.Models;
using sigao.api.Attributes;

namespace sigao.api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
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
                var projectMasterDtos = await _projectMasterService.GetAllAsync();
                return Ok(projectMasterDtos);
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
                return Ok(projectMasterDtos);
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
                return Ok(projectMasterDtos);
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