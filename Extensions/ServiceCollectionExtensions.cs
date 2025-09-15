
using Microsoft.AspNetCore.Http;
using sigao.api.Interfaces;
using sigao.api.Repositories;
using sigao.api.Services;
using sigao.api.Core.Services;
using sigao.api.Core.Interfaces;
using sigao.api.Core.BusinessLogic;

namespace sigao.api.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddApplicationServices(this IServiceCollection services)
        {
            // Register HTTP context accessor for accessing user information
            services.AddHttpContextAccessor();

            // Register Services
            services.AddScoped<IProjectMasterService, ProjectMasterService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IUserProjectAccessService, UserProjectAccessService>();
            services.AddScoped<IDirectionService, DirectionService>();
            services.AddScoped<IDivisionService, DivisionService>();
            services.AddScoped<IProjectService, ProjectService>();
            services.AddScoped<INotificationService, NotificationService>();
            services.AddScoped<IProjectPropertiesService, ProjectPropertiesService>();
            services.AddScoped<IAuthenticationService, AuthenticationService>();
            services.AddScoped<IFileStorageService, FileStorageService>();
            services.AddScoped<IDocumentService, DocumentService>();
            services.AddScoped<IDocumentValidationService, DocumentValidationService>();
            services.AddScoped<IPermissionService, DocumentPermissionService>();
            services.AddScoped<IDocumentManagementService, DocumentManagementService>();
            services.AddScoped<IDocumentSearchService, DocumentSearchService>();
            services.AddScoped<IBulkOperationService, BulkOperationService>();
            services.AddScoped<SIGAO_API_2.Interfaces.IProgressTrackingService, SIGAO_API_2.Services.ProgressTrackingService>();
            services.AddScoped<IDocumentCacheService, DocumentCacheService>();
            services.AddScoped<IWorkflowPermissionService, WorkflowPermissionService>();
            services.AddScoped<IAuditLogService, AuditLogService>();
            
            // Register Utilities
            services.AddScoped<sigao.api.Utilities.OrphanedDocumentHelper>();
            
            //core services
            services.AddScoped<IProjectHistoryService, ProjectHistoryService>();
            services.AddScoped<IBidManager, BidManager>();
            services.AddScoped<IBidService, BidService>();

            return services;
        }

        public static IServiceCollection AddAuthenticationServices(this IServiceCollection services)
        {
            // Register Authentication Services
            services.AddScoped<IPasswordService, PasswordService>();
            services.AddScoped<IJwtService, JwtService>();
            // IAuthenticationService is already registered in AddApplicationServices
            // services.AddScoped<IAuthenticationService, AuthenticationService>();

            return services;
        }

        public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
        {
            // Register Repositories
            services.AddScoped<IProjectMasterRepository, ProjectMasterRepository>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IUserProjectAccessRepository, UserProjectAccessRepository>();
            services.AddScoped<IDirectionRepository, DirectionRepository>();
            services.AddScoped<IDivisionRepository, DivisionRepository>();
            services.AddScoped<IProjectRepository, ProjectRepository>();
            services.AddScoped<INotificationRepository, NotificationRepository>();
            services.AddScoped<IProjectHistoryRepository, ProjectHistoryRepository>();
            services.AddScoped<IDocumentRepository, DocumentRepository>();

            return services;
        }
    }
}