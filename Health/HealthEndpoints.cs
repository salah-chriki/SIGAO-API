using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace sigao.api.Health
{
    /// <summary>
    /// GET /health/live: the process answers (no dependency is touched; a failing database must not get the process
    /// restarted in a loop). GET /health/ready: the database and the document store, 200 when both are fine and 503
    /// otherwise, with one line per dependency. Both are anonymous, like any probe, and say nothing an attacker can
    /// use: statuses and fixed descriptions only.
    /// </summary>
    public static class HealthEndpoints
    {
        public const string ReadyTag = "ready";

        public static IServiceCollection AddSigaoHealthChecks(this IServiceCollection services)
        {
            services.AddHealthChecks()
                .AddCheck<DatabaseHealthCheck>(DatabaseHealthCheck.Name, tags: [ReadyTag])
                .AddCheck<DocumentStorageHealthCheck>(DocumentStorageHealthCheck.Name, tags: [ReadyTag]);
            return services;
        }

        public static void MapSigaoHealthChecks(this IEndpointRouteBuilder app)
        {
            app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false, ResponseWriter = Write })
                .AllowAnonymous();
            app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains(ReadyTag), ResponseWriter = Write })
                .AllowAnonymous();
        }

        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

        private static Task Write(HttpContext context, HealthReport report)
        {
            context.Response.ContentType = "application/json";
            context.Response.Headers.CacheControl = "no-store";
            return context.Response.WriteAsync(JsonSerializer.Serialize(new
            {
                status = report.Status.ToString(),
                version = Logging.LoggingSetup.Version,
                checks = report.Entries.Select(e => new
                {
                    name = e.Key,
                    status = e.Value.Status.ToString(),
                    description = e.Value.Description,
                    data = e.Value.Data.Count > 0 ? e.Value.Data : null,
                }),
            }, JsonOptions));
        }
    }
}
