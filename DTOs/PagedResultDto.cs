namespace sigao.api.DTOs
{
    // One page of a list, and how many rows match in all (GET users/page, GET projectMasters/page)
    public class PagedResultDto<T>
    {
        public List<T> Items { get; set; } = [];
        public int Total { get; set; }
    }

    // The page a client asks for. A missing or invalid page is page 1; a missing or invalid size is the default
    // one, and a size above the maximum is cut down to it (the endpoints exist so a list is never sent whole).
    public static class PageRequest
    {
        public const int DefaultPageSize = 20;
        public const int MaxPageSize = 100;

        public static (int Page, int PageSize) Normalize(int? page, int? pageSize) =>
            (Math.Max(page ?? 1, 1), pageSize is > 0 ? Math.Min(pageSize.Value, MaxPageSize) : DefaultPageSize);

        // The filter dropdowns send "all" for "no filter"; an absent, empty or blank value means the same
        public static bool IsAny(string? value) => string.IsNullOrWhiteSpace(value) || value.Trim() == "all";

        // An exact-match filter: no filter, or the row's value equals the requested one (spaces around it ignored)
        public static bool Accepts(string? filter, string? value) => IsAny(filter) || value == filter!.Trim();
    }

    // Filters of GET users/page: the search (Utilities/SearchText rules) on the full name and the email, an exact
    // match on role, direction and division, and the account status.
    public class UserPageQuery
    {
        public string? Search { get; set; }
        public string? Role { get; set; }
        public string? DirectionId { get; set; }
        public string? DivisionId { get; set; }
        // Utilities/AccountStatus: active, inactive, locked, password, never
        public string? Status { get; set; }
        public int? Page { get; set; }
        public int? PageSize { get; set; }
    }

    // A row of GET users/page: the user and the account state the list shows (Utilities/AccountStatus.Of)
    public class UserListItemDto : UserDto
    {
        public string AccountStatus { get; set; } = string.Empty;
        public DateTime? LastLoginAt { get; set; }
    }

    // Filters of GET projectMasters/page: the search (Utilities/SearchText rules) on the title, the identifier and the
    // description, and an exact match on direction, division, priority, nature, passation mode, PPM (yes / no) and the
    // year of the planned launch.
    public class ProjectMasterPageQuery
    {
        public string? Search { get; set; }
        public string? DirectionId { get; set; }
        public string? DivisionId { get; set; }
        public string? Priority { get; set; }
        public string? Nature { get; set; }
        public string? PassationMode { get; set; }
        // "yes" (in the PPM) or "no"
        public string? Ppm { get; set; }
        public string? LaunchYear { get; set; }
        public int? Page { get; set; }
        public int? PageSize { get; set; }
    }
}
