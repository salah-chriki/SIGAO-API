using Microsoft.EntityFrameworkCore;
using sigao.api.Data;

namespace sigao.api.Utilities
{
    public static class UserAccessHelper
    {
        public static async Task<(List<string> DirectionIds, List<string> DivisionIds)> GetUserAccessListsAsync(AppDbContext context, string userId)
        {
            // Get all access records for the user
            // read-only: callers only need the id lists, and tracking these rows made EF fix them up into
            // User.ProjectAccesses of users loaded later in the same request, changing those responses
            var userAccessList = await context.UserProjectAccess
                .AsNoTracking()
                .Where(ua => ua.UserId == userId)
                .ToListAsync();

            if (userAccessList.Count == 0)
                return (new List<string>(), new List<string>());

            // Build a list of direction and division IDs the user has access to
            var directionIds = userAccessList
                .Where(ua => ua.DirectionId != null && ua.DivisionId == null) // Direction-level access
                .Select(ua => ua.DirectionId)
                .Distinct()
                .ToList();

            var divisionIds = userAccessList
                .Where(ua => ua.DivisionId != null) // Division-level access
                .Select(ua => ua.DivisionId)
                .Distinct()
                .ToList();

            return (directionIds.Select(id => id!).ToList(), divisionIds.Select(id => id!).ToList());
        }
    }
}
