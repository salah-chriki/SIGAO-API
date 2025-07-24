using sigao.api.DTOs;
using sigao.api.Models;

public interface IProjectPropertiesService
    {
        void UpdateProjectProperties(Project project, ProjectDto projectDto);
    }
