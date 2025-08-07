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
        
        // Helper method to map ProjectMaster to ProjectMasterDto with DirectionId
        // private ProjectMasterDto MapToProjectMasterDto(ProjectMaster projectMaster)
        // {
        //     var projectMasterDto = new ProjectMasterDto
        //     {
        //         Id = projectMaster.Id,
        //         Identifier = projectMaster.Identifier,
        //         Title = projectMaster.Title,
        //         Description = projectMaster.Description,
        //         DivisionId = projectMaster.DivisionId,
        //         Priority = projectMaster.Priority,
        //         StartDate = projectMaster.StartDate,
        //         Nature = projectMaster.Nature,
        //         PassationMode = projectMaster.PassationMode,
        //         IsPpm = projectMaster.IsPpm,
        //         CreatedAt = projectMaster.CreatedAt,
        //         UpdatedAt = projectMaster.UpdatedAt,
        //         DirectionId = projectMaster.Division?.DirectionId
        //     };
            
        //     return projectMasterDto;
        // }
        
        // Helper method to map a collection of ProjectMasters to ProjectMasterDtos
        // private IEnumerable<ProjectMasterDto> MapToProjectMasterDtos(IEnumerable<ProjectMaster> projectMasters)
        // {
        //     return projectMasters.Select(MapToProjectMasterDto);
        // }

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
        [RequireRole("Admin", "ST")]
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
        [RequireRole("Admin", "ST")]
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
        [RequireRole("Admin")]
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
    }
} 