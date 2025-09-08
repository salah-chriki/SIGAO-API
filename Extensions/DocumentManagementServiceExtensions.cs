using Microsoft.Extensions.Options;
using sigao.api.Interfaces;
using sigao.api.Models;
using sigao.api.Services;
using sigao.api.Repositories;
using sigao.api.Utilities;

namespace sigao.api.Extensions
{
    public static class DocumentManagementServiceExtensions
    {
        public static IServiceCollection AddDocumentManagement(
            this IServiceCollection services, 
            IConfiguration configuration)
        {
            // Configure document management options
            services.Configure<DocumentManagementOptions>(
                configuration.GetSection("DocumentManagement"));
            
            // Configure file storage options (backward compatibility)
            services.Configure<FileStorageOptions>(options =>
            {
                var docOptions = configuration.GetSection("DocumentManagement").Get<DocumentManagementOptions>();
                if (docOptions != null)
                {
                    options.StoragePath = docOptions.StoragePath;
                    options.MaxFileSize = docOptions.MaxFileSize;
                    options.AllowedMimeTypes = docOptions.AllowedMimeTypes;
                }
                else
                {
                    // Fallback to FileStorage section
                    configuration.GetSection("FileStorage").Bind(options);
                }
            });
            
            // Register core services
            services.AddScoped<IFileStorageService, FileStorageService>();
            services.AddScoped<IDocumentRepository, DocumentRepository>();
            services.AddScoped<IDocumentService, DocumentService>();
            
            // Validate configuration on startup
            services.AddSingleton<IValidateOptions<DocumentManagementOptions>, 
                DocumentManagementOptionsValidator>();
            
            return services;
        }
        
        public static IServiceCollection AddDocumentManagementWithCustomStorage(
            this IServiceCollection services,
            IConfiguration configuration,
            Func<IServiceProvider, IFileStorageService> storageServiceFactory)
        {
            services.Configure<DocumentManagementOptions>(
                configuration.GetSection("DocumentManagement"));
            
            services.AddScoped(storageServiceFactory);
            services.AddScoped<IDocumentRepository, DocumentRepository>();
            services.AddScoped<IDocumentService, DocumentService>();
            
            services.AddSingleton<IValidateOptions<DocumentManagementOptions>, 
                DocumentManagementOptionsValidator>();
            
            return services;
        }
    }
    
    public class DocumentManagementOptionsValidator : IValidateOptions<DocumentManagementOptions>
    {
        public ValidateOptionsResult Validate(string? name, DocumentManagementOptions options)
        {
            var failures = new List<string>();
            
            if (string.IsNullOrWhiteSpace(options.StoragePath))
            {
                failures.Add("StoragePath is required");
            }
            
            if (options.MaxFileSize <= 0)
            {
                failures.Add("MaxFileSize must be greater than 0");
            }
            
            if (options.AllowedMimeTypes == null || options.AllowedMimeTypes.Length == 0)
            {
                failures.Add("At least one MIME type must be allowed");
            }
            
            if (options.MaxConcurrentUploads <= 0)
            {
                failures.Add("MaxConcurrentUploads must be greater than 0");
            }
            
            if (options.CacheDurationDays <= 0 || options.CacheDurationDays > 365)
            {
                failures.Add("CacheDurationDays must be between 1 and 365");
            }
            
            return failures.Count > 0 
                ? ValidateOptionsResult.Fail(failures)
                : ValidateOptionsResult.Success;
        }
    }
}