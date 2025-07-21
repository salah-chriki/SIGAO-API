using sigao.api.DTOs;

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
            dto.DirectionId = project.Initiator?.Division?.DirectionId;
            dto.DivisionId = project.Initiator?.DivisionId;
            dto.Bids = project.Bids;
            dto.History = project.History;
            dto.CreatedAt = project.CreatedAt;
            dto.UpdatedAt = project.UpdatedAt;
            return dto;
        }

        public static IEnumerable<ProjectDto> ToDtos(IEnumerable<Project> projects)
        {
            return projects.Select(ToDto);
        }
    }
}