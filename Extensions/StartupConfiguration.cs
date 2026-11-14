namespace sigao.api.Extensions
{
    /// <summary>
    /// What the configuration must hold before the API serves anything (production-readiness audit 2026-11-14).
    /// Missing mandatory settings stop the start-up with one message that names them all, instead of a first request
    /// failing later with a SQL or null-reference error. Settings that are present but look like a developer's
    /// machine are reported as warnings: they are legitimate on a test server, and a mistake in production.
    /// </summary>
    public static class StartupConfiguration
    {
        public const string CommittedJwtPlaceholder = "your-256-bit-secret-key-here-change-in-production-environment-for-security";

        /// <summary>Mandatory settings that are missing or unusable; empty when the API can start.</summary>
        public static List<string> Errors(IConfiguration configuration, IHostEnvironment environment)
        {
            var errors = new List<string>();
            var local = environment.IsDevelopment() || environment.IsEnvironment("Testing");

            if (string.IsNullOrWhiteSpace(configuration.GetConnectionString("DefaultConnection")))
                errors.Add("ConnectionStrings:DefaultConnection is not set (environment variable ConnectionStrings__DefaultConnection). No database is assumed by default.");

            var jwtKey = configuration["Jwt:SecretKey"];
            if (string.IsNullOrWhiteSpace(jwtKey))
                errors.Add("Jwt:SecretKey is not set (environment variable Jwt__SecretKey).");
            // The key in appsettings.json is public (it is in the repository): anyone holding it can mint an Admin
            // token. Outside Development and the test host the real key comes from the environment (audit SEC-02).
            else if (!local && (jwtKey == CommittedJwtPlaceholder || jwtKey.Length < 32))
                errors.Add("Jwt:SecretKey is the committed placeholder or shorter than 32 characters; set Jwt__SecretKey for this environment.");

            if (string.IsNullOrWhiteSpace(configuration["Jwt:Issuer"]) || string.IsNullOrWhiteSpace(configuration["Jwt:Audience"]))
                errors.Add("Jwt:Issuer and Jwt:Audience must both be set.");

            if (string.IsNullOrWhiteSpace(configuration["DocumentManagement:StoragePath"]) && string.IsNullOrWhiteSpace(configuration["FileStorage:StoragePath"]))
                errors.Add("DocumentManagement:StoragePath is not set: uploaded documents would have nowhere to go.");

            if (!local && configuration.GetValue<bool>("DevTools:AllowHistoryDelete"))
                errors.Add("DevTools:AllowHistoryDelete is true outside Development: history deletion is a development tool.");

            return errors;
        }

        /// <summary>Settings that work but look like a development machine. Empty in Development and in the test host.</summary>
        public static List<string> Warnings(IConfiguration configuration, IHostEnvironment environment)
        {
            var warnings = new List<string>();
            if (environment.IsDevelopment() || environment.IsEnvironment("Testing")) return warnings;

            var frontend = configuration["Frontend:BaseUrl"] ?? "";
            if (!Uri.TryCreate(frontend, UriKind.Absolute, out var frontendUri))
                warnings.Add("Frontend:BaseUrl is not an absolute URL: password-reset e-mails would carry a broken link.");
            else if (frontendUri.IsLoopback)
                warnings.Add("Frontend:BaseUrl points at this machine (localhost): password-reset links sent by e-mail will not open for users.");
            else if (frontendUri.Scheme != Uri.UriSchemeHttps)
                warnings.Add("Frontend:BaseUrl is not HTTPS: sessions and password-reset links would travel in clear text.");

            var smtpHost = configuration["Smtp:Host"] ?? "";
            if (string.IsNullOrWhiteSpace(smtpHost))
                warnings.Add("Smtp:Host is not set: password-reset e-mails cannot be sent.");
            else if (smtpHost.Contains("mailtrap", StringComparison.OrdinalIgnoreCase))
                warnings.Add("Smtp:Host is a Mailtrap sandbox: e-mails are captured there and never reach users.");

            var storage = configuration["DocumentManagement:StoragePath"] ?? configuration["FileStorage:StoragePath"] ?? "";
            if (!string.IsNullOrWhiteSpace(storage) && !Path.IsPathRooted(storage))
                warnings.Add($"DocumentManagement:StoragePath is relative ('{storage}'): documents are stored under the folder the process starts in, and a new release folder would start empty. Use an absolute path outside the application folder.");

            if (!configuration.GetValue<bool>("DocumentManagement:EnableVirusScan"))
                warnings.Add("DocumentManagement:EnableVirusScan is false: uploaded files are not scanned by the server's antivirus.");

            if ((configuration["AllowedHosts"] ?? "*") == "*")
                warnings.Add("AllowedHosts is '*': set it to the host name(s) the reverse proxy forwards.");

            return warnings;
        }
    }
}
