using sigao.api.DTOs;
using sigao.api.Models;

namespace sigao.api.Interfaces
{
    public interface IBidService
    {
        void UpdateBids(Project project, ProjectDto projectDto);
    }
}
