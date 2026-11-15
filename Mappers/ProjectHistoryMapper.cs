using sigao.api.DTOs;

namespace sigao.api.Mappers
{
    public static class ProjectHistoryMapper
    {
        public static ProjectHistoryDto ToDto(ProjectHistory projectHistory)
        {
            var projectHistoryDto = new ProjectHistoryDto
            {
                Id = projectHistory.Id,
                Timestamp = projectHistory.Timestamp,
                ProjectId = projectHistory.ProjectId ?? string.Empty,
                ProjectName = projectHistory.Project?.Dao?.Title ?? string.Empty,
                UserId = projectHistory.User?.Id ?? string.Empty,
                UserName = projectHistory.User?.FullName ?? string.Empty,
                // the role at the time of the entry; older entries only have the author's current role
                Role = projectHistory.ActorRole ?? projectHistory.User?.Role ?? string.Empty,
                Action = projectHistory.Action,
                Stage = projectHistory.Stage,
                Details = projectHistory.Details,
                ActionDate = projectHistory.ActionDate,
                EndDate = projectHistory.EndDate != null ? projectHistory.EndDate : null,
                MarketId = projectHistory.MarketId
            };

            return projectHistoryDto;
        }

        public static IEnumerable<ProjectHistoryDto> ToDtos(IEnumerable<ProjectHistory> projectHistories)
        {
            return projectHistories.Select(ToDto);
        }

        public static ProjectHistory ToModel(ProjectHistoryDto dto, string? projectId = null)
        {
            return new ProjectHistory
            {
                Timestamp = dto.Timestamp,
                UserId = dto.UserId ?? string.Empty,
                ActorRole = string.IsNullOrEmpty(dto.Role) ? null : dto.Role,
                ProjectId = projectId ?? string.Empty,
                Action = dto.Action,
                Stage = dto.Stage,
                ActionDate = dto.ActionDate,
                Details = dto.Details ?? string.Empty,
                EndDate = dto.EndDate,
                MarketId = dto.MarketId
            };
        }
        public static List<ProjectHistory> ToModelList(IEnumerable<ProjectHistoryDto> dtos, string? projectId = null)
            => dtos.Select(dto => ToModel(dto, projectId)).ToList();
    }
}
