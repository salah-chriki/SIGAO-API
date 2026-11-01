using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using sigao.api.Interfaces;
using sigao.api.Attributes;
using sigao.api.DTOs;

namespace sigao.api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;

        public UsersController(IUserService userService)
        {
            _userService = userService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
                if (currentUserRole == "Admin")
                {
                    var allUserDtos = await _userService.GetAllWithDetailsAsync();
                    return Ok(allUserDtos);
                }

                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrWhiteSpace(currentUserId))
                {
                    return BadRequest("Invalid user token");
                }

                var userDtos = await _userService.GetAllWithDetailsByUserAccessAsync(currentUserId);
                return Ok(userDtos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        // One filtered page of the list GetAll serves: the same scope for the same viewer, { items, total }
        [HttpGet("page")]
        public async Task<IActionResult> GetPage([FromQuery] UserPageQuery query)
        {
            try
            {
                var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
                if (currentUserRole == "Admin")
                {
                    return Ok(await _userService.GetPageAsync(null, query));
                }

                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrWhiteSpace(currentUserId))
                {
                    return BadRequest("Invalid user token");
                }

                return Ok(await _userService.GetPageAsync(currentUserId, query));
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("{id}")]
        [RequireRole("Admin")]
        public async Task<IActionResult> Get(string id)
        {
            try
            {
                var userDto = await _userService.GetByIdWithDetailsAsync(id);
                if (userDto == null)
                    return NotFound();
                return Ok(userDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("email/{email}")]
        [RequireRole("Admin")]
        public async Task<IActionResult> GetByEmail(string email)
        {
            try
            {
                var userDto = await _userService.GetByEmailAsync(email);
                if (userDto == null)
                    return NotFound();
                return Ok(userDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("active")]
        [RequireRole("Admin")]
        public async Task<IActionResult> GetActiveUsers()
        {
            try
            {
                var userDtos = await _userService.GetActiveUsersAsync();
                return Ok(userDtos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("details")]
        [RequireRole("Admin")]
        public async Task<IActionResult> GetAllWithDetails()
        {
            try
            {
                var userDtos = await _userService.GetAllWithDetailsAsync();
                return Ok(userDtos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("profile")]
        public async Task<IActionResult> GetMyProfile()
        {
            try
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(currentUserId))
                {
                    return BadRequest("Invalid user token");
                }

                var userDto = await _userService.GetByIdWithDetailsAsync(currentUserId);
                if (userDto == null)
                    return NotFound();
                return Ok(userDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("{id}/details")]
        public async Task<IActionResult> GetWithDetails(string id)
        {
            try
            {
                // Allow users to access their own details, or require admin role for others
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;

                if (currentUserId != id && currentUserRole != "Admin")
                {
                    return Forbid("You can only access your own user details unless you are an administrator");
                }

                var userDto = await _userService.GetByIdWithDetailsAsync(id);
                if (userDto == null)
                    return NotFound();
                return Ok(userDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPost]
        [RequireRole("Admin")]
        public async Task<IActionResult> Create(CreateUserRequest createUserRequest)
        {
            try
            {
                var userDto = await _userService.CreateAsync(createUserRequest);
                return CreatedAtAction(nameof(Get), new { id = userDto.Id }, userDto);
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
        public async Task<IActionResult> Update(string id, UpdateUserRequest updateUserRequest)
        {
            try
            {
                // Allow users to update their own profile, or require admin role for others
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;

                if (currentUserId != id && currentUserRole != "Admin")
                {
                    return Forbid("You can only update your own profile unless you are an administrator");
                }

                await _userService.UpdateAsync(id, updateUserRequest, callerIsAdmin: currentUserRole == "Admin");
                var userDto = await _userService.GetByIdWithDetailsAsync(id);
                if (userDto != null)
                {
                    return Ok(userDto);
                }
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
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
                await _userService.DeleteAsync(id);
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

        // One-off data repair: administrators only, and a POST because it writes
        [HttpPost("fill-direction-id-in-users")]
        [RequireRole("Admin")]
        public async Task<IActionResult> FillDirectionIdInUsers()
        {
            try
            {
                await _userService.FillDirectionIdInUsersAsync();
                return NoContent();
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
    }
}
