using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using sigao.api.Models;

namespace sigao.api.Health
{
    /// <summary>
    /// Readiness of the document store: the configured folder exists (or can be created) and the service account can
    /// write to it. A read-only or missing share is the usual cause of "upload failed" after a server move.
    /// </summary>
    public sealed class DocumentStorageHealthCheck(IOptions<FileStorageOptions> options, ILogger<DocumentStorageHealthCheck> logger) : IHealthCheck
    {
        public const string Name = "document-storage";

        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                var root = Path.GetFullPath(options.Value.StoragePath);
                Directory.CreateDirectory(root);
                var probe = Path.Combine(root, $".health-{Guid.NewGuid():N}.tmp");
                File.WriteAllBytes(probe, [0]);
                File.Delete(probe);
                return Task.FromResult(HealthCheckResult.Healthy("writable"));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                logger.LogError(ex, "Document storage health check failed");
                return Task.FromResult(HealthCheckResult.Unhealthy("not writable"));
            }
        }
    }
}
