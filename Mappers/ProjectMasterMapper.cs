using sigao.api.DTOs;

namespace sigao.api.Mappers
{
    public static class ProjectMasterMapper
    {
        public static ProjectMasterDto ToDto(ProjectMaster projectMaster)
        {
            var projectMasterDto = new ProjectMasterDto
            {
                Id = projectMaster.Id,
                Identifier = projectMaster.Identifier,
                Title = projectMaster.Title,
                Description = projectMaster.Description,
                DivisionId = projectMaster.DivisionId,
                Priority = projectMaster.Priority,
                ExpectedLaunchDate = projectMaster.ExpectedLaunchDate,
                Nature = projectMaster.Nature,
                PassationMode = projectMaster.PassationMode,
                IsPpm = projectMaster.IsPpm,
                CreatedAt = projectMaster.CreatedAt,
                UpdatedAt = projectMaster.UpdatedAt,
                DirectionId = projectMaster.Division?.DirectionId
            };
            return projectMasterDto;
        }

        public static IEnumerable<ProjectMasterDto> ToDtos(IEnumerable<ProjectMaster> projectMasters)
        {
            return projectMasters.Select(ToDto);
        }

        public static ProjectMasterSummaryDto ToSummaryDto(ProjectMaster projectMaster)
        {
            return new ProjectMasterSummaryDto
            {
                Id = projectMaster.Id,
                Identifier = projectMaster.Identifier,
                Title = projectMaster.Title,
                DirectionId = projectMaster.Division?.DirectionId ?? string.Empty,
                DivisionId = projectMaster.DivisionId ?? string.Empty,
                Priority = projectMaster.Priority,
                ExpectedLaunchDate = projectMaster.ExpectedLaunchDate,
                Nature = projectMaster.Nature,
                PassationMode = projectMaster.PassationMode,
                IsPpm = projectMaster.IsPpm,
                ProjectsCount = projectMaster.Projects?.Count ?? 0,
                CreatedAt = projectMaster.CreatedAt
            };
        }

        public static IEnumerable<ProjectMasterSummaryDto> ToSummaryDtos(IEnumerable<ProjectMaster> projectMasters)
        {
            return projectMasters.Select(ToSummaryDto);
        }
    }
} 