using sigao.api.DTOs;

namespace sigao.api.Mappers
{
    public static class NotificationMapper
    {
        public static NotificationDto ToDto(Notification notification)
        {
            return new NotificationDto
            {
                Id = notification.Id,
                UserId = notification.UserId ?? string.Empty,
                ActorName = notification.Actor?.FullName ?? string.Empty,
                ActorRole = notification.Actor?.Role ?? string.Empty,
                ActorId= notification.ActorId ?? string.Empty,
                ProjectId = notification.ProjectId ?? string.Empty,
                ProjectName = notification.Project?.Name ?? string.Empty,
                Message = notification.Message,
                IsRead = notification.IsRead,
                CreatedAt = notification.CreatedAt
            };
        }

        public static IEnumerable<NotificationDto> ToDtos(IEnumerable<Notification> notifications)
        {
            return notifications.Select(ToDto);
        }

        public static Notification ToModel(NotificationDto dto)
        {
            return new Notification
            {
                Id = dto.Id,
                UserId = dto.UserId,
                ProjectId = dto.ProjectId,
                ActorId = dto.ActorId,
                Message = dto.Message,
                IsRead = dto.IsRead,
                CreatedAt = dto.CreatedAt
            };
        }
    }
}