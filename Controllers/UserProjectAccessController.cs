using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using sigao.api.Interfaces;
using sigao.api.DTOs;
using sigao.api.Services;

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

        private ObjectResult Refused(string reason) =>
            StatusCode(403, new { error = new { code = "INSUFFICIENT_PERMISSIONS", message = reason } });

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetByUserId(string userId, [FromServices] IUserManagementGuard guard)
        {
            if (!await guard.CanManageUsersAsync(User)) return Refused("Vous n'avez pas le droit de gérer les comptes utilisateurs.");
            var projectAccesses = await _userProjectAccessService.GetByUserIdAsync(userId);
            return Ok(projectAccesses);
        }

        [HttpPost]
        public async Task<IActionResult> Create(UserProjectAccessDto userProjectAccessDto, [FromServices] IUserManagementGuard guard)
        {
            if (await guard.RefusalAsync(User, userProjectAccessDto.UserId, null, null) is { } reason) return Refused(reason);
            await guard.AuditAsync(UserAuditOperations.AccessChange, userProjectAccessDto.UserId, null,
                new { added = new { userProjectAccessDto.DirectionId, userProjectAccessDto.DivisionId } });
            var created = await _userProjectAccessService.CreateAsync(new Models.UserProjectAccess
            {
                UserId = userProjectAccessDto.UserId,
                DirectionId = userProjectAccessDto.DirectionId,
                DivisionId = userProjectAccessDto.DivisionId
            });
            return CreatedAtAction(nameof(GetByUserId), new { userId = created.UserId }, created);
        }

        [HttpDelete("user/{userId}")]
        public async Task<IActionResult> DeleteByUserId(string userId, [FromServices] IUserManagementGuard guard)
        {
            if (await guard.RefusalAsync(User, userId, null, null) is { } reason) return Refused(reason);
            await guard.AuditAsync(UserAuditOperations.AccessChange, userId, null, new { removedAll = true });
            await _userProjectAccessService.DeleteByUserIdAsync(userId);
            return NoContent();
        }
    }
}
