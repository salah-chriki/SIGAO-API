namespace sigao.api.DTOs
{
    // One page of a list, and how many rows match in all (GET users/page, GET projectMasters/page)
    public class PagedResultDto<T>
    {
        public List<T> Items { get; set; } = new();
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

        // The filter dropdowns send "all" for "no filter"; an absent or empty value means the same
        public static bool IsAny(string? value) => string.IsNullOrEmpty(value) || value == "all";
    }

    // Filters of GET users/page. They reproduce the /users page's client-side rules: a case-insensitive
    // "contains" on the full name (not trimmed), and an exact match on role, direction and division.
    public class UserPageQuery
    {
        public string? Search { get; set; }
        public string? Role { get; set; }
        public string? DirectionId { get; set; }
        public string? DivisionId { get; set; }
        public int? Page { get; set; }
        public int? PageSize { get; set; }
    }

    // Filters of GET projectMasters/page. They reproduce the /projects-cadres page's client-side rules: a
    // case-insensitive "contains" on the title or the identifier (not trimmed), and an exact match on direction and priority.
    public class ProjectMasterPageQuery
    {
        public string? Search { get; set; }
        public string? DirectionId { get; set; }
        public string? Priority { get; set; }
        public int? Page { get; set; }
        public int? PageSize { get; set; }
    }
}
