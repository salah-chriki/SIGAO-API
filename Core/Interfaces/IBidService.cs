using sigao.api.DTOs;
using sigao.api.Models;

namespace sigao.api.Core.Interfaces
{
    public interface IBidService
    {
        void UpdateBids(Project project, ProjectDto projectDto);
    }
}
