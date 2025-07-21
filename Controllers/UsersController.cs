using Microsoft.AspNetCore.Mvc;
using sigao.api.Interfaces;
using sigao.api.DTOs;



namespace sigao.api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;

        public UsersController(IUserService userService)
        {
            _userService = userService;
        }

        // Helper method to map User to UserDto with DirectionId
        private UserDto MapToUserDto(User user)
        {
            var userDto = new UserDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role,
                IsActive = user.IsActive,
                DivisionId = user.DivisionId,
                CreatedAt = user.CreatedAt,
                UpdatedAt = user.UpdatedAt,
                DirectionId = user.Division?.DirectionId
            };
            
            return userDto;
        }

        // Helper method to map a collection of Users to UserDtos
        private IEnumerable<UserDto> MapToUserDtos(IEnumerable<User> users)
        {
            return users.Select(MapToUserDto);
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var users = await _userService.GetAllWithDetailsAsync();
                var userDtos = MapToUserDtos(users);
                return Ok(userDtos);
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
                var user = await _userService.GetByIdWithDetailsAsync(id);
                if (user == null)
                    return NotFound();

                var userDto = MapToUserDto(user);
                return Ok(userDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("email/{email}")]
        public async Task<IActionResult> GetByEmail(string email)
        {
            try
            {
                var user = await _userService.GetByEmailAsync(email);
                if (user == null)
                    return NotFound();

                // Get the user with details to include Division and Direction
                var userWithDetails = await _userService.GetByIdWithDetailsAsync(user.Id);
                var userDto = MapToUserDto(userWithDetails!);
                return Ok(userDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("active")]
        public async Task<IActionResult> GetActiveUsers()
        {
            try
            {
                var users = await _userService.GetActiveUsersAsync();

                // Get all users with details to include Division and Direction
                var usersWithDetails = await _userService.GetAllWithDetailsAsync();
                var activeUsersWithDetails = usersWithDetails.Where(u => u.IsActive);

                var userDtos = MapToUserDtos(activeUsersWithDetails);
                return Ok(userDtos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("details")]
        public async Task<IActionResult> GetAllWithDetails()
        {
            try
            {
                var users = await _userService.GetAllWithDetailsAsync();
                var userDtos = MapToUserDtos(users);
                return Ok(userDtos);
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
                var user = await _userService.GetByIdWithDetailsAsync(id);
                if (user == null)
                    return NotFound();

                var userDto = MapToUserDto(user);
                return Ok(userDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create(User user)
        {
            try
            {
                var created = await _userService.CreateAsync(user);

                // Get the created user with details to include Division and Direction
                var createdWithDetails = await _userService.GetByIdWithDetailsAsync(created.Id);
                var userDto = MapToUserDto(createdWithDetails!);

                return CreatedAtAction(nameof(Get), new { id = created.Id }, userDto);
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
        public async Task<IActionResult> Update(string id, User user)
        {
            try
            {
                await _userService.UpdateAsync(id, user);

                // Get the updated user with details to include Division and Direction
                var updatedUser = await _userService.GetByIdWithDetailsAsync(id);
                if (updatedUser != null)
                {
                    var userDto = MapToUserDto(updatedUser);
                    return Ok(userDto);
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
    }
}