using sigao.api.Interfaces;
using sigao.api.Repositories;
using sigao.api.Services;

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
            // IFileStorageService, IDocumentService and IDocumentRepository: AddDocumentManagement (Program.cs)
            services.AddScoped<IDocumentValidationService, DocumentValidationService>();
            services.AddScoped<IPermissionService, DocumentPermissionService>();
            services.AddScoped<IDossierService, DossierService>();
            services.AddScoped<IDocumentReviewService, DocumentReviewService>();
            services.AddScoped<IDossierArchiveService, DossierArchiveService>();
            services.AddScoped<IAlertService, AlertService>();
            // the clock every workflow date is read from (today, stage thresholds, bid opening, move stamps);
            // the tests pin it (ApiFactory) so working-day dates in snapshots do not move with the calendar
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<AlertCache>(); // perf/round-4: shared by every request, dropped on any write
            services.AddSingleton<FollowUpCache>(); // perf round 5: each dossier's follow-up, dropped on any write
            services.AddSingleton<ReadCache>(); // perf round 5: the summary rows of a scope, dropped on any write
            services.AddScoped<IDocumentManagementService, DocumentManagementService>();
            services.AddScoped<IDocumentSearchService, DocumentSearchService>();
            services.AddScoped<IBulkOperationService, BulkOperationService>();
            services.AddScoped<IWorkflowPermissionService, WorkflowPermissionService>();
            services.AddScoped<IUserPermissionService, UserPermissionService>();
            services.AddScoped<IUserManagementGuard, UserManagementGuard>();
            services.AddScoped<IWorkflowNotifier, WorkflowNotifier>();

            //core services
            services.AddScoped<IProjectHistoryService, ProjectHistoryService>();
            services.AddScoped<IWorkCalendarService, WorkCalendarService>(); // holidays + per-stage wait thresholds
            services.AddScoped<IDossierHoldService, DossierHoldService>(); // who holds a dossier, since when
            services.AddScoped<IBottleneckService, BottleneckService>(); // « Délais et goulets »
            services.AddScoped<IConsultationService, ConsultationService>(); // user consultation before production
            services.AddScoped<IHolidayImpactService, HolidayImpactService>(); // which dossiers a holiday change moves
            services.AddScoped<IExternalHolidaySource, ExternalHolidaySource>(); // optional outside holiday list (off by default)
            services.AddHttpClient(ExternalHolidaySource.ClientName, c => c.Timeout = TimeSpan.FromSeconds(6));
            services.AddScoped<IBidManager, BidManager>();
            services.AddScoped<IMarketService, MarketService>();

            return services;
        }

        public static IServiceCollection AddAuthenticationServices(this IServiceCollection services)
        {
            // Register Authentication Services
            services.AddScoped<IPasswordService, PasswordService>();
            services.AddScoped<IJwtService, JwtService>();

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

            return services;
        }
    }
}
