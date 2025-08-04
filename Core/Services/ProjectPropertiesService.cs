using sigao.api.DTOs;
using sigao.api.Models;
using Serilog;

namespace sigao.api.Core.Services
{
   
    public class ProjectPropertiesService : IProjectPropertiesService
    {
        public ProjectPropertiesService() {}

        public void UpdateProjectProperties(Project project, ProjectDto projectDto)
        {
            Log.Information("Updating properties for project {ProjectId}", project.Id);

            project.Name = projectDto.Name;
            project.ProjectMasterId = projectDto.ProjectMasterId;
            project.InitiatorId = projectDto.InitiatorId;
            project.Stage = projectDto.Stage;
            project.Dao = projectDto.Dao;
            project.Contract = projectDto.Contract;
            project.AwardedBidId = projectDto.AwardedBidId;

            Log.Information("Successfully updated properties for project {ProjectId}", project.Id);
        }
    }
}
