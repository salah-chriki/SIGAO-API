using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using sigao.api.Interfaces;
using sigao.api.DTOs;
using sigao.api.Attributes;

namespace sigao.api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class UserProjectAccessController : ControllerBase
    {
        private readonly IUserProjectAccessService _userProjectAccessService;

        public UserProjectAccessController(IUserProjectAccessService userProjectAccessService)
        {
            _userProjectAccessService = userProjectAccessService;
        }

        [HttpGet("user/{userId}")]
        [RequireRole("Admin")]
        public async Task<IActionResult> GetByUserId(string userId)
        {
            try
            {
                var projectAccesses = await _userProjectAccessService.GetByUserIdAsync(userId);
                return Ok(projectAccesses);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPost]
        [RequireRole("Admin")]
        public async Task<IActionResult> Create(UserProjectAccessDto userProjectAccessDto)
        {
            try
            {
                var created = await _userProjectAccessService.CreateAsync(new Models.UserProjectAccess
                {
                    UserId = userProjectAccessDto.UserId,
                    DirectionId = userProjectAccessDto.DirectionId,
                    DivisionId = userProjectAccessDto.DivisionId
                });
                return CreatedAtAction(nameof(GetByUserId), new { userId = created.UserId }, created);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpDelete("user/{userId}")]
        [RequireRole("Admin")]
        public async Task<IActionResult> DeleteByUserId(string userId)
        {
            try
            {
                await _userProjectAccessService.DeleteByUserIdAsync(userId);
                return NoContent();
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
    }
}
