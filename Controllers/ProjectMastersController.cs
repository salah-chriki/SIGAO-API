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
        
        // Helper method to map ProjectMaster to ProjectMasterDto with DirectionId
        private ProjectMasterDto MapToProjectMasterDto(ProjectMaster projectMaster)
        {
            var projectMasterDto = new ProjectMasterDto
            {
                Id = projectMaster.Id,
                Identifier = projectMaster.Identifier,
                Title = projectMaster.Title,
                Description = projectMaster.Description,
                DivisionId = projectMaster.DivisionId,
                Priority = projectMaster.Priority,
                StartDate = projectMaster.StartDate,
                Nature = projectMaster.Nature,
                PassationMode = projectMaster.PassationMode,
                IsPpm = projectMaster.IsPpm,
                CreatedAt = projectMaster.CreatedAt,
                UpdatedAt = projectMaster.UpdatedAt,
                DirectionId = projectMaster.Division?.DirectionId
            };
            
            return projectMasterDto;
        }
        
        // Helper method to map a collection of ProjectMasters to ProjectMasterDtos
        private IEnumerable<ProjectMasterDto> MapToProjectMasterDtos(IEnumerable<ProjectMaster> projectMasters)
        {
            return projectMasters.Select(MapToProjectMasterDto);
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var projectMasters = await _projectMasterService.GetAllAsync();
                var projectMasterDtos = MapToProjectMasterDtos(projectMasters);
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
                var projectMaster = await _projectMasterService.GetByIdAsync(id);
                if (projectMaster == null)
                    return NotFound();
                    
                var projectMasterDto = MapToProjectMasterDto(projectMaster);
                return Ok(projectMasterDto);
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
                
                // Get the created project master with details to include Division and Direction
                var createdWithDetails = await _projectMasterService.GetByIdAsync(created.Id);
                var projectMasterDto = MapToProjectMasterDto(createdWithDetails!);
                
                return CreatedAtAction(nameof(Get), new { id = created.Id }, projectMasterDto);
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
                
                // Get the updated project master with details to include Division and Direction
                var updatedProjectMaster = await _projectMasterService.GetByIdAsync(id);
                if (updatedProjectMaster != null)
                {
                    var projectMasterDto = MapToProjectMasterDto(updatedProjectMaster);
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
                var projectMasters = await _projectMasterService.GetByDirectionAsync(directionId);
                var projectMasterDtos = MapToProjectMasterDtos(projectMasters);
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
                var projectMasters = await _projectMasterService.GetByDivisionAsync(divisionId);
                var projectMasterDtos = MapToProjectMasterDtos(projectMasters);
                return Ok(projectMasterDtos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
    }
} 