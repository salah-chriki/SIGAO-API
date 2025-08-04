using sigao.api.DTOs;
using sigao.api.Models;

namespace sigao.api.Mappers
{
    public static class ProjectMapper
    {
        public static ProjectDto ToDto(Project project)
        {
            if (project == null) throw new ArgumentNullException(nameof(project));
            var dto = new ProjectDto();
            dto.Id = project.Id;
            dto.ProjectMasterId = project.ProjectMasterId;
            dto.Name = project.Name;
            dto.InitiatorId = project.InitiatorId;
            dto.InitiatorName = project.Initiator?.FullName;
            dto.Stage = project.Stage;
            dto.AwardedBidId = project.AwardedBidId;
            dto.DirectionId = project.ProjectMaster?.Division?.DirectionId ?? string.Empty;
            dto.DivisionId = project.ProjectMaster?.DivisionId ?? string.Empty;
            dto.Bids = project.Bids;
            dto.Dao = project.Dao;
            dto.History = ProjectHistoryMapper.ToDtos(project.History).ToList();    
            dto.Contract = project.Contract;
            dto.CreatedAt = project.CreatedAt;
            dto.UpdatedAt = project.UpdatedAt;
            return dto;
        }

        public static IEnumerable<ProjectDto> ToDtos(IEnumerable<Project> projects)
        {
            return projects.Select(ToDto);
        }

        public static Project ToModel(ProjectDto dto)
        {
            if (dto == null) throw new ArgumentNullException(nameof(dto));
            var project = new Project();
            project.Id = dto.Id;
            project.ProjectMasterId = dto.ProjectMasterId;
            project.Name = dto.Name;
            project.InitiatorId = dto.InitiatorId;
            project.Stage = dto.Stage;
            project.AwardedBidId = dto.AwardedBidId;
            // project.DirectionId and DivisionId are not in Project model, skip
            project.Dao = dto.Dao;
            project.Bids = dto.Bids;
            project.History = ProjectHistoryMapper.ToModelList(dto.History,dto.Id) ;
            project.Contract = dto.Contract;
            project.CreatedAt = dto.CreatedAt;
            project.UpdatedAt = dto.UpdatedAt;
            return project;
        }
    }
}