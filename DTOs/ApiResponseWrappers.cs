using sigao.api.Models;

namespace sigao.api.DTOs
{
    public class DirectionsResponse
    {
        public IEnumerable<Direction> Directions { get; set; } = new List<Direction>();
    }

    public class DivisionsResponse
    {
        public IEnumerable<Division> Divisions { get; set; } = new List<Division>();
    }

    public class UsersResponse
    {
        public IEnumerable<User> Users { get; set; } = new List<User>();
    }

    public class ProjectMastersResponse
    {
        public IEnumerable<ProjectMaster> ProjectMasters { get; set; } = new List<ProjectMaster>();
    }

    public class ProjectsResponse
    {
        public IEnumerable<Project> Projects { get; set; } = new List<Project>();
    }

    public class NotificationsResponse
    {
        public IEnumerable<Notification> Notifications { get; set; } = new List<Notification>();
    }

    public class UnifiedDataResponse
    {
        public IEnumerable<Direction> Directions { get; set; } = new List<Direction>();
        public IEnumerable<Division> Divisions { get; set; } = new List<Division>();
        public IEnumerable<User> Users { get; set; } = new List<User>();
        public IEnumerable<ProjectMaster> ProjectMasters { get; set; } = new List<ProjectMaster>();
        public IEnumerable<Project> Projects { get; set; } = new List<Project>();
        public IEnumerable<Notification> Notifications { get; set; } = new List<Notification>();
    }
}
