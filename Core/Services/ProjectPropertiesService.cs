using sigao.api.DTOs;
using Microsoft.Extensions.Logging;
using sigao.api.Models;

namespace sigao.api.Core.Services
{
   
    public class ProjectPropertiesService : IProjectPropertiesService
    {
        private readonly ILogger<ProjectPropertiesService> _logger;

        public ProjectPropertiesService(ILogger<ProjectPropertiesService> logger)
        {
            _logger = logger;
        }

        public void UpdateProjectProperties(Project project, ProjectDto projectDto)
        {
            _logger.LogInformation("Updating properties for project {ProjectId}", project.Id);

            project.Name = projectDto.Name;
            project.ProjectMasterId = projectDto.ProjectMasterId;
            project.InitiatorId = projectDto.InitiatorId;
            project.Stage = projectDto.Stage;
            project.Dao = projectDto.Dao;
            project.Contract = projectDto.Contract;
            project.AwardedBidId = projectDto.AwardedBidId;

            _logger.LogInformation("Successfully updated properties for project {ProjectId}", project.Id);
        }
    }
}
