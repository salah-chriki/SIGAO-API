using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using sigao.api.Interfaces;
using sigao.api.DTOs;

namespace sigao.api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DataController : ControllerBase
    {
        private readonly IDirectionService _directionService;
        private readonly IDivisionService _divisionService;
        private readonly IUserService _userService;
        private readonly IProjectMasterService _projectMasterService;
        private readonly IProjectService _projectService;
        private readonly INotificationService _notificationService;

        public DataController(
            IDirectionService directionService,
            IDivisionService divisionService,
            IUserService userService,
            IProjectMasterService projectMasterService,
            IProjectService projectService,
            INotificationService notificationService)
        {
            _directionService = directionService;
            _divisionService = divisionService;
            _userService = userService;
            _projectMasterService = projectMasterService;
            _projectService = projectService;
            _notificationService = notificationService;
        }

        [HttpGet("all")]
        public async Task<IActionResult> GetAllData()
        {
            try
            {
                var currentUserRole = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
                var currentUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

                IEnumerable<Direction> directions;
                IEnumerable<Division> divisions;
                IEnumerable<ProjectMasterDto> projectMasters;
                IEnumerable<ProjectDto> projects;

                if (currentUserRole == "Admin")
                {
                    directions = await _directionService.GetAllAsync();
                    divisions = await _divisionService.GetAllAsync();
                    projectMasters = await _projectMasterService.GetAllAsync();
                    projects = await _projectService.GetAllAsync();
                }
                else
                {
                    directions = await _directionService.GetAllAsync(currentUserId ?? "");
                    divisions = await _divisionService.GetAllAsync(currentUserId ?? "");
                    projectMasters = await _projectMasterService.GetAllAsync(currentUserId ?? "");
                    projects = await _projectService.GetAllAsync(currentUserId ?? "");
                }

                // The same scope as GET /api/users and GET /api/notifications/my-notifications (audit SEC-07)
                var users = currentUserRole == "Admin"
                    ? await _userService.GetAllAsync()
                    : await _userService.GetAllWithDetailsByUserAccessAsync(currentUserId ?? "");
                var notifications = currentUserRole == "Admin"
                    ? await _notificationService.GetAllAsync()
                    : await _notificationService.GetByUserWithProjectAccessAsync(currentUserId ?? "");

                // Return a flat array combining all data
                var allData = new List<object>();
                allData.AddRange(directions);
                allData.AddRange(divisions);
                allData.AddRange(users);
                allData.AddRange(projectMasters);
                allData.AddRange(projects);
                allData.AddRange(notifications);

                return Ok(allData);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
    }
}
