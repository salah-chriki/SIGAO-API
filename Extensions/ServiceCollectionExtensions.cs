using sigao.api.Interfaces;
using sigao.api.Repositories;
using sigao.api.Services;

namespace sigao.api.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddApplicationServices(this IServiceCollection services)
        {
            // Register Services
            services.AddScoped<IProjectMasterService, ProjectMasterService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IDirectionService, DirectionService>();
            services.AddScoped<IDivisionService, DivisionService>();
            services.AddScoped<IProjectService, ProjectService>();
            services.AddScoped<INotificationService, NotificationService>();

            return services;
        }

        public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
        {
            // Register Repositories
            services.AddScoped<IProjectMasterRepository, ProjectMasterRepository>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IDirectionRepository, DirectionRepository>();
            services.AddScoped<IDivisionRepository, DivisionRepository>();
            services.AddScoped<IProjectRepository, ProjectRepository>();
            services.AddScoped<INotificationRepository, NotificationRepository>();
            services.AddScoped<IProjectHistoryRepository, ProjectHistoryRepository>();

            return services;
        }
    }
}