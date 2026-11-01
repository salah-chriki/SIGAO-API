using System.ComponentModel.DataAnnotations;

namespace sigao.api.Models
{
    /// <summary>
    /// Configuration options for security middleware
    /// </summary>
    public class SecurityOptions
    {
        /// <summary>
        /// Whether to enable rate limiting
        /// </summary>
        public bool EnableRateLimiting { get; set; } = true;

        /// <summary>
        /// Maximum number of requests per time window
        /// </summary>
        [Range(1, 10000, ErrorMessage = "Rate limit max requests must be between 1 and 10000")]
        public int RateLimitMaxRequests { get; set; } = 100;

        /// <summary>
        /// Time window for rate limiting in minutes
        /// </summary>
        [Range(1, 60, ErrorMessage = "Rate limit window must be between 1 and 60 minutes")]
        public int RateLimitWindowMinutes { get; set; } = 15;

        /// <summary>
        /// Whether to enable input validation and sanitization
        /// </summary>
        public bool EnableInputValidation { get; set; } = true;

        /// <summary>
        /// Whether to enable access logging
        /// </summary>
        public bool EnableAccessLogging { get; set; } = true;

        /// <summary>
        /// Whether to enable IP-based monitoring
        /// </summary>
        public bool EnableIpMonitoring { get; set; } = true;

        /// <summary>
        /// List of trusted IP addresses that bypass rate limiting
        /// </summary>
        public string[] TrustedIpAddresses { get; set; } = Array.Empty<string>();

        /// <summary>
        /// List of blocked IP addresses
        /// </summary>
        public string[] BlockedIpAddresses { get; set; } = Array.Empty<string>();

        /// <summary>
        /// Whether to enable malware scanning integration
        /// </summary>
        public bool EnableMalwareScanning { get; set; } = false;

        /// <summary>
        /// Malware scanning API endpoint
        /// </summary>
        public string? MalwareScanningEndpoint { get; set; }

        /// <summary>
        /// Malware scanning API key
        /// </summary>
        public string? MalwareScanningApiKey { get; set; }

        /// <summary>
        /// Maximum file size for malware scanning in bytes
        /// </summary>
        [Range(1, long.MaxValue)]
        public long MaxMalwareScanFileSize { get; set; } = 50 * 1024 * 1024; // 50MB

        /// <summary>
        /// Whether to log security events to audit log
        /// </summary>
        public bool LogSecurityEvents { get; set; } = true;

        /// <summary>
        /// Whether to enable CORS protection
        /// </summary>
        public bool EnableCorsProtection { get; set; } = true;

        /// <summary>
        /// Allowed CORS origins
        /// </summary>
        public string[] AllowedCorsOrigins { get; set; } = Array.Empty<string>();

        /// <summary>
        /// Whether to enable request size limits
        /// </summary>
        public bool EnableRequestSizeLimits { get; set; } = true;

        /// <summary>
        /// Maximum request body size in bytes
        /// </summary>
        [Range(1, long.MaxValue)]
        public long MaxRequestBodySize { get; set; } = 100 * 1024 * 1024; // 100MB

        /// <summary>
        /// Whether to enable SQL injection protection
        /// </summary>
        public bool EnableSqlInjectionProtection { get; set; } = true;

        /// <summary>
        /// Whether to enable XSS protection
        /// </summary>
        public bool EnableXssProtection { get; set; } = true;

        /// <summary>
        /// Whether to enable path traversal protection
        /// </summary>
        public bool EnablePathTraversalProtection { get; set; } = true;

        /// <summary>
        /// Custom security patterns to block (regex patterns)
        /// </summary>
        public string[] CustomBlockPatterns { get; set; } = Array.Empty<string>();

        /// <summary>
        /// Whether to enable detailed security logging
        /// </summary>
        public bool EnableDetailedSecurityLogging { get; set; } = false;
    }
}
