using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using sigao.api.Interfaces;
using sigao.api.Attributes;
using sigao.api.DTOs;
using sigao.api.Services;

namespace sigao.api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly IUserManagementGuard _guard;

        public UsersController(IUserService userService, IUserManagementGuard guard)
        {
            _userService = userService;
            _guard = guard;
        }

        private string? CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        // Admin, or a user holding ManageUsers (FunctionalAdmin by default): see UserManagementGuard
        private async Task<IActionResult?> DenyUnlessManagerAsync() =>
            await _guard.CanManageUsersAsync(User) ? null
                : StatusCode(403, new { error = new { code = "INSUFFICIENT_PERMISSIONS", message = "Vous n'avez pas le droit de gérer les comptes utilisateurs." } });

        private ObjectResult Refused(string reason) =>
            StatusCode(403, new { error = new { code = "INSUFFICIENT_PERMISSIONS", message = reason } });

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            if (await _guard.CanManageUsersAsync(User))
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

        // One filtered page of the list GetAll serves: the same scope for the same viewer, { items, total }
        [HttpGet("page")]
        public async Task<IActionResult> GetPage([FromQuery] UserPageQuery query)
        {
            if (await _guard.CanManageUsersAsync(User))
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

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(string id)
        {
            if (await DenyUnlessManagerAsync() is { } denied) return denied;
            var userDto = await _userService.GetByIdWithDetailsAsync(id);
            if (userDto == null)
                return NotFound();
            return Ok(userDto);
        }

        [HttpGet("email/{email}")]
        public async Task<IActionResult> GetByEmail(string email)
        {
            if (await DenyUnlessManagerAsync() is { } denied) return denied;
            var userDto = await _userService.GetByEmailAsync(email);
            if (userDto == null)
                return NotFound();
            return Ok(userDto);
        }

        [HttpGet("active")]
        public async Task<IActionResult> GetActiveUsers()
        {
            if (await DenyUnlessManagerAsync() is { } denied) return denied;
            var userDtos = await _userService.GetActiveUsersAsync();
            return Ok(userDtos);
        }

        [HttpGet("details")]
        public async Task<IActionResult> GetAllWithDetails()
        {
            if (await DenyUnlessManagerAsync() is { } denied) return denied;
            var userDtos = await _userService.GetAllWithDetailsAsync();
            return Ok(userDtos);
        }

        [HttpGet("profile")]
        public async Task<IActionResult> GetMyProfile()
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

        [HttpGet("{id}/details")]
        public async Task<IActionResult> GetWithDetails(string id)
        {
            // Allow users to access their own details, or require admin role for others
            var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;

            if (currentUserId != id && currentUserRole != "Admin" && !await _guard.CanManageUsersAsync(User))
            {
                return Forbid();
            }

            var userDto = await _userService.GetByIdWithDetailsAsync(id);
            if (userDto == null)
                return NotFound();
            return Ok(userDto);
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateUserRequest createUserRequest)
        {
            try
            {
                if (await _guard.RefusalAsync(User, null, createUserRequest.Role, createUserRequest.Permissions) is { } reason) return Refused(reason);
                var userDto = await _userService.CreateAsync(createUserRequest);
                await _guard.AuditAsync(UserAuditOperations.Create, userDto.Id, userDto.Email, new
                {
                    role = createUserRequest.Role,
                    createUserRequest.DirectionId,
                    createUserRequest.DivisionId,
                    permissions = createUserRequest.Permissions,
                    accesses = createUserRequest.ProjectAccesses?.Count() ?? 0,
                });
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
        }

        [HttpPatch("{id}")]
        public async Task<IActionResult> Update(string id, UpdateUserRequest updateUserRequest)
        {
            try
            {
                // Allow users to update their own profile, or require admin role for others
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;

                // Someone else's account: user managers only, within their limits. Your own: name and e-mail
                // (role, status, permissions and scope stay with an Admin).
                var managing = currentUserId != id || currentUserRole == "Admin";
                if (managing && await _guard.RefusalAsync(User, id, currentUserRole == "Admin" ? null : updateUserRequest.Role, updateUserRequest.Permissions) is { } reason)
                    return Refused(reason);

                var before = await _userService.GetByIdWithDetailsAsync(id);
                await _userService.UpdateAsync(id, updateUserRequest, callerIsAdmin: managing);
                if (managing)
                {
                    await _guard.AuditAsync(UserAuditOperations.Update, id, updateUserRequest.Email, new
                    {
                        role = new { before = before?.Role, after = updateUserRequest.Role },
                        isActive = new { before = before?.IsActive, after = updateUserRequest.IsActive },
                        directionId = new { before = before?.DirectionId, after = updateUserRequest.DirectionId },
                        divisionId = new { before = before?.DivisionId, after = updateUserRequest.DivisionId },
                        permissions = updateUserRequest.Permissions,
                        accesses = updateUserRequest.ProjectAccesses?.Count(),
                    });
                }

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
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id)
        {
            try
            {
                if (id == CurrentUserId) return Refused("Vous ne pouvez pas supprimer votre propre compte.");
                if (await _guard.RefusalAsync(User, id, null, null) is { } reason) return Refused(reason);
                var target = await _userService.GetByIdWithDetailsAsync(id);
                await _userService.DeleteAsync(id);
                await _guard.AuditAsync(UserAuditOperations.Delete, id, target?.Email, new { role = target?.Role, fullName = target?.FullName });
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }

        // One-off data repair: administrators only, and a POST because it writes
        [HttpPost("fill-direction-id-in-users")]
        [RequireRole("Admin")]
        public async Task<IActionResult> FillDirectionIdInUsers()
        {
            await _userService.FillDirectionIdInUsersAsync();
            return NoContent();
        }
    }
}
