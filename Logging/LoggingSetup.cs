using System.Globalization;
using System.Reflection;
using System.Security.Claims;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

namespace sigao.api.Logging
{
    /// <summary>
    /// Serilog for the API. Levels, sinks and file paths come from the "Serilog" section of the configuration so
    /// operations can tune them per environment (e.g. Serilog__MinimumLevel__Default=Debug); what must hold in every
    /// environment is set here: masking of personal data and secrets, the standard enrichers, and the security log.
    /// </summary>
    public static class LoggingSetup
    {
        public const string ApplicationName = "SIGAO-API";

        /// <summary>
        /// The release on every event: SIGAO_VERSION set by the deployment (build number, git sha), else the assembly
        /// version (0.0.0.0 while the csproj has GenerateAssemblyInfo=false).
        /// </summary>
        public static readonly string Version =
            Environment.GetEnvironmentVariable("SIGAO_VERSION") is { Length: > 0 } v ? v
            : Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "unknown";

        /// <summary>Console-only logger for the few lines written before the host (and its configuration) exists.</summary>
        public static Serilog.ILogger CreateBootstrapLogger() =>
            new LoggerConfiguration()
                .MinimumLevel.Information()
                .Enrich.With(new SensitiveDataEnricher())
                .Enrich.WithProperty("Application", ApplicationName)
                .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] (bootstrap) {Message:lj}{NewLine}{Exception}",
                    formatProvider: CultureInfo.InvariantCulture)
                .CreateLogger();

        public static void Configure(HostBuilderContext context, IServiceProvider services, LoggerConfiguration configuration)
        {
            configuration
                .ReadFrom.Configuration(context.Configuration)
                .ReadFrom.Services(services)
                .Enrich.FromLogContext()
                .Enrich.WithMachineName()
                .Enrich.WithEnvironmentName()
                .Enrich.WithThreadId()
                .Enrich.WithProperty("Application", ApplicationName)
                .Enrich.WithProperty("Version", Version)
                // Registered last so it also sees the properties every other enricher added
                .Enrich.With(new SensitiveDataEnricher());

            var security = context.Configuration.GetSection("Logging:Security");
            if (security.GetValue("Enabled", true))
            {
                var path = security.GetValue("Path", "logs/security/sigao-security-.json")!;
                var retained = security.GetValue("RetainedFileCountLimit", 365);
                configuration.WriteTo.Logger(sub => sub
                    .Filter.ByIncludingOnly(e => e.Properties.ContainsKey(SecurityEvents.PropertyName))
                    .WriteTo.File(
                        new CompactJsonFormatter(),
                        path,
                        rollingInterval: RollingInterval.Day,
                        retainedFileCountLimit: retained,
                        fileSizeLimitBytes: 100L * 1024 * 1024,
                        rollOnFileSizeLimit: true,
                        shared: true));
            }
        }

        /// <summary>One summary event per HTTP request: method, route, status, duration, caller.</summary>
        public static IApplicationBuilder UseSigaoRequestLogging(this IApplicationBuilder app) =>
            app.UseSerilogRequestLogging(options =>
            {
                options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0} ms";
                options.GetLevel = GetLevel;
                options.EnrichDiagnosticContext = (diagnostics, http) =>
                {
                    diagnostics.Set("ClientIp", http.Connection.RemoteIpAddress?.ToString()!);
                    diagnostics.Set("UserAgent", http.Request.Headers.UserAgent.ToString());
                    // The route template ("api/projects/{id}") groups requests in searches better than the raw path
                    if (http.GetEndpoint() is RouteEndpoint endpoint)
                        diagnostics.Set("RoutePattern", endpoint.RoutePattern.RawText!);
                    if (http.User.Identity?.IsAuthenticated == true)
                    {
                        diagnostics.Set("UserId", http.User.FindFirst(ClaimTypes.NameIdentifier)?.Value!);
                        diagnostics.Set("UserRole", http.User.FindFirst(ClaimTypes.Role)?.Value!);
                    }
                    if (http.Response.ContentLength is { } length)
                        diagnostics.Set("ResponseLength", length);
                };
            });

        /// <summary>5xx and unhandled exceptions are errors, 4xx warnings, slow requests warnings, the rest information.</summary>
        public static LogEventLevel GetLevel(HttpContext http, double elapsedMs, Exception? ex)
        {
            if (ex != null || http.Response.StatusCode >= 500) return LogEventLevel.Error;
            // 401 on an expired session and 404 on a probe are routine but worth seeing once each
            if (http.Response.StatusCode >= 400) return LogEventLevel.Warning;
            if (elapsedMs > SlowRequestThresholdMs) return LogEventLevel.Warning;
            if (http.Request.Path.StartsWithSegments("/health") || http.Request.Path == "/") return LogEventLevel.Verbose;
            return LogEventLevel.Information;
        }

        public const double SlowRequestThresholdMs = 3000;
    }
}
