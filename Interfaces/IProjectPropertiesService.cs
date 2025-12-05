using sigao.api.DTOs;
using sigao.api.Models;

namespace sigao.api.Interfaces
{
    public interface IProjectPropertiesService
    {
        void UpdateProjectProperties(Project project, ProjectDto projectDto);
    }
}
