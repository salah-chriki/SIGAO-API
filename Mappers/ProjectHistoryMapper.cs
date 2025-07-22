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
                UserId = projectHistory.User.Id,
                UserName = projectHistory.User.FullName,
                Role = projectHistory.User.Role,
                Action = projectHistory.Action,
                Stage = projectHistory.Stage,
                Details = projectHistory.Details,
                ActionDate = projectHistory.ActionDate,
                EndDate = projectHistory.EndDate != null ? projectHistory.EndDate : null
            };

            return projectHistoryDto;
        }

        public static IEnumerable<ProjectHistoryDto> ToDtos(IEnumerable<ProjectHistory> projectHistories)
        {
            return projectHistories.Select(ToDto);
        }
    }
}