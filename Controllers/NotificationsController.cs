using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using sigao.api.Interfaces;
using sigao.api.DTOs;
using sigao.api.Attributes;
using sigao.api.Utilities;

namespace sigao.api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class NotificationsController : ControllerBase
    {
        private readonly INotificationService _notificationService;
        private readonly IProjectService _projectService;

        public NotificationsController(INotificationService notificationService, IProjectService projectService)
        {
            _notificationService = notificationService;
            _projectService = projectService;
        }

        // A notification is its recipient's (or an Admin's): anyone else gets the 404 an unknown id gets (audit SEC-06)
        private async Task<IActionResult?> DenyUnlessOwnAsync(string id)
        {
            var notification = await _notificationService.GetByIdAsync(id);
            if (notification == null || (!User.IsAdmin() && notification.UserId != User.FindFirst(ClaimTypes.NameIdentifier)?.Value))
                return NotFound();
            return null;
        }

        [HttpGet]
        [RequireRole("Admin")]
        public async Task<IActionResult> GetAll([FromQuery] string? userId)
        {
            try
            {
                var allNotifications = await _notificationService.GetAllAsync();
                return Ok(allNotifications);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(string id)
        {
            try
            {
                if (await DenyUnlessOwnAsync(id) is { } denied) return denied;
                return Ok(await _notificationService.GetByIdAsync(id));
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("my-notifications")]
        public async Task<IActionResult> GetMyNotifications()
        {
            try
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(currentUserId))
                {
                    return BadRequest("Invalid user token");
                }

                var notifications = await _notificationService.GetByUserWithProjectAccessAsync(currentUserId);
                return Ok(notifications);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("my-notifications/unread")]
        public async Task<IActionResult> GetMyUnreadNotifications()
        {
            try
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(currentUserId))
                {
                    return BadRequest("Invalid user token");
                }

                var notifications = await _notificationService.GetUnreadByUserWithProjectAccessAsync(currentUserId);
                return Ok(notifications);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetByUser(string userId)
        {
            try
            {
                // Allow users to access their own notifications, or require admin role for others
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;

                if (currentUserId != userId && currentUserRole != "Admin")
                {
                    return Forbid("You can only access your own notifications unless you are an administrator");
                }

                var notifications = await _notificationService.GetByUserAsync(userId);
                return Ok(notifications);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("user/{userId}/unread")]
        public async Task<IActionResult> GetUnreadByUser(string userId)
        {
            try
            {
                // Allow users to access their own notifications, or require admin role for others
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;

                if (currentUserId != userId && currentUserRole != "Admin")
                {
                    return Forbid("You can only access your own notifications unless you are an administrator");
                }

                var notifications = await _notificationService.GetUnreadByUserAsync(userId);
                return Ok(notifications);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("project/{projectId}")]
        public async Task<IActionResult> GetByProject(string projectId)
        {
            try
            {
                if (await this.DenyUnlessInScopeAsync(_projectService, projectId) is { } denied) return denied;
                var notifications = await _notificationService.GetByProjectAsync(projectId);
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                return Ok(User.IsAdmin() ? notifications : notifications.Where(n => n.UserId == currentUserId));
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create(NotificationDto notificationDto)
        {
            try
            {
                // The sender is the caller, and only about a project in their scope (audit SEC-06)
                if (await this.DenyUnlessInScopeAsync(_projectService, notificationDto.ProjectId) is { } denied) return denied;
                notificationDto.ActorId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
                var created = await _notificationService.CreateAsync(notificationDto);
                return Ok(created);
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

        [HttpPatch("{id}")]
        public async Task<IActionResult> Update(string id, Notification notification)
        {
            try
            {
                if (await DenyUnlessOwnAsync(id) is { } denied) return denied;
                await _notificationService.UpdateAsync(id, notification);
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

        [HttpPatch("{id}/mark-read")]
        public async Task<IActionResult> MarkAsRead(string id)
        {
            try
            {
                if (await DenyUnlessOwnAsync(id) is { } denied) return denied;
                await _notificationService.MarkAsReadAsync(id);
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

        [HttpPut("my-notifications/mark-all-read")]
        public async Task<IActionResult> MarkAllMyNotificationsAsRead()
        {
            try
            {
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(currentUserId))
                {
                    return BadRequest("Invalid user token");
                }

                await _notificationService.MarkAllAsReadByUserAsync(currentUserId);
                return NoContent();
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpPut("user/{userId}/mark-all-read")]
        public async Task<IActionResult> MarkAllAsReadByUser(string userId)
        {
            try
            {
                // Allow users to mark their own notifications as read, or require admin role for others
                var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;

                if (currentUserId != userId && currentUserRole != "Admin")
                {
                    return Forbid("You can only mark your own notifications as read unless you are an administrator");
                }

                await _notificationService.MarkAllAsReadByUserAsync(userId);
                return NoContent();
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
                if (await DenyUnlessOwnAsync(id) is { } denied) return denied;
                await _notificationService.DeleteAsync(id);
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
