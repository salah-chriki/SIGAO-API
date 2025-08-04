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
                var directions = await _directionService.GetAllAsync();
                var divisions = await _divisionService.GetAllAsync();
                var users = await _userService.GetAllAsync();
                var projectMasters = await _projectMasterService.GetAllAsync();
                var projects = await _projectService.GetAllAsync();
                var notifications = await _notificationService.GetAllAsync();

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