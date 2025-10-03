using sigao.api.DTOs;
using sigao.api.Models;
using Serilog;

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
            project.AwardedBidId = projectDto.AwardedBidId;

            // Update DAO properties individually to preserve entity relationships
            project.Dao.Title = projectDto.Dao.Title;
            project.Dao.Description = projectDto.Dao.Description;
            project.Dao.EstimatedBudget = projectDto.Dao.EstimatedBudget;
            project.Dao.ExpectedLaunchDate = projectDto.Dao.ExpectedLaunchDate;
            project.Dao.Reference = projectDto.Dao.Reference;
            project.Dao.IsPublished = projectDto.Dao.IsPublished;
            project.Dao.CommissionTransmission = projectDto.Dao.CommissionTransmission;
            project.Dao.DaoSigned = projectDto.Dao.DaoSigned;
            
            // Update revisions by replacing the collection
            project.Dao.Revisions = projectDto.Dao.Revisions;

            project.Contract = projectDto.Contract;

            _logger.LogInformation("Successfully updated properties for project {ProjectId}", project.Id);
        }
    }
}