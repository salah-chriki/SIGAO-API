using System.Net;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using sigao.api.Models;

namespace sigao.api.Middleware
{
    /// <summary>
    /// Middleware for comprehensive security validation and protection
    /// </summary>
    public class SecurityMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<SecurityMiddleware> _logger;
        private readonly SecurityOptions _options;
        private readonly Dictionary<string, List<DateTime>> _rateLimitTracker;
        private readonly object _rateLimitLock = new object();

        // Common attack patterns
        private static readonly Regex[] AttackPatterns = new[]
        {
            new Regex(@"<script[^>]*>.*?</script>", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            new Regex(@"javascript:", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            new Regex(@"on\w+\s*=", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            new Regex(@"union\s+select", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            new Regex(@"drop\s+table", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            new Regex(@"insert\s+into", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            new Regex(@"delete\s+from", RegexOptions.IgnoreCase | RegexOptions.Compiled),
            new Regex(@"\.\./", RegexOptions.Compiled),
            new Regex(@"\\\.\\\.\\", RegexOptions.Compiled)
        };

        public SecurityMiddleware(
            RequestDelegate next,
            ILogger<SecurityMiddleware> logger,
            IOptions<SecurityOptions> options)
        {
            _next = next;
            _logger = logger;
            _options = options.Value;
            _rateLimitTracker = new Dictionary<string, List<DateTime>>();
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                // Skip security checks for health checks and static files
                if (ShouldSkipSecurityCheck(context.Request.Path))
                {
                    await _next(context);
                    return;
                }

                // Rate limiting
                if (_options.EnableRateLimiting && !await CheckRateLimitAsync(context))
                {
                    await HandleRateLimitExceededAsync(context);
                    return;
                }

                // Input validation and sanitization
                if (_options.EnableInputValidation && !ValidateInput(context))
                {
                    await HandleMaliciousInputAsync(context);
                    return;
                }

                // Add security headers
                AddSecurityHeaders(context);

                // Store the access log information to be logged after authentication
                var accessLogInfo = CaptureAccessLogInfo(context);

                await _next(context);

                // IP-based access logging after authentication has been processed
                if (_options.EnableAccessLogging)
                {
                    LogAccess(accessLogInfo, context);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in security middleware");
                await HandleSecurityErrorAsync(context, ex);
            }
        }

        private bool ShouldSkipSecurityCheck(PathString path)
        {
            var skipPaths = new[]
            {
                "/health",
                "/metrics",
                "/favicon.ico",
                "/uploads/documents",
                "/swagger"
            };

            return skipPaths.Any(skipPath => path.StartsWithSegments(skipPath));
        }

        private async Task<bool> CheckRateLimitAsync(HttpContext context)
        {
            var clientId = GetClientIdentifier(context);
            var now = DateTime.UtcNow;
            var windowStart = now.AddMinutes(-_options.RateLimitWindowMinutes);

            lock (_rateLimitLock)
            {
                if (!_rateLimitTracker.ContainsKey(clientId))
                {
                    _rateLimitTracker[clientId] = new List<DateTime>();
                }

                var requests = _rateLimitTracker[clientId];
                
                // Remove old requests outside the window
                requests.RemoveAll(r => r < windowStart);

                // Check if limit exceeded
                if (requests.Count >= _options.RateLimitMaxRequests)
                {
                    _logger.LogWarning("Rate limit exceeded for client {ClientId}. {RequestCount} requests in {WindowMinutes} minutes",
                        clientId, requests.Count, _options.RateLimitWindowMinutes);
                    return false;
                }

                // Add current request
                requests.Add(now);
                return true;
            }
        }

        private bool ValidateInput(HttpContext context)
        {
            try
            {
                // Check query parameters
                foreach (var param in context.Request.Query)
                {
                    if (ContainsMaliciousContent(param.Value))
                    {
                        _logger.LogWarning("Malicious content detected in query parameter {ParamName} from {ClientId}",
                            param.Key, GetClientIdentifier(context));
                        return false;
                    }
                }

                // Check headers for common attack vectors
                foreach (var header in context.Request.Headers)
                {
                    if (ContainsMaliciousContent(header.Value))
                    {
                        _logger.LogWarning("Malicious content detected in header {HeaderName} from {ClientId}",
                            header.Key, GetClientIdentifier(context));
                        return false;
                    }
                }

                // Check path for directory traversal
                var path = context.Request.Path.Value ?? string.Empty;
                if (path.Contains("../") || path.Contains("..\\") || path.Contains("%2e%2e"))
                {
                    _logger.LogWarning("Directory traversal attempt detected in path {Path} from {ClientId}",
                        path, GetClientIdentifier(context));
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating input for client {ClientId}", GetClientIdentifier(context));
                return false;
            }
        }

        private bool ContainsMaliciousContent(string input)
        {
            if (string.IsNullOrEmpty(input))
                return false;

            return AttackPatterns.Any(pattern => pattern.IsMatch(input));
        }

        private void AddSecurityHeaders(HttpContext context)
        {
            var response = context.Response;

            // Prevent clickjacking
            if (!response.Headers.ContainsKey("X-Frame-Options"))
            {
                response.Headers["X-Frame-Options"] = "DENY";
            }

            // Prevent MIME type sniffing
            if (!response.Headers.ContainsKey("X-Content-Type-Options"))
            {
                response.Headers["X-Content-Type-Options"] = "nosniff";
            }

            // Enable XSS protection
            if (!response.Headers.ContainsKey("X-XSS-Protection"))
            {
                response.Headers["X-XSS-Protection"] = "1; mode=block";
            }

            // Strict transport security (HTTPS only)
            if (context.Request.IsHttps && !response.Headers.ContainsKey("Strict-Transport-Security"))
            {
                response.Headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
            }

            // Content security policy
            if (!response.Headers.ContainsKey("Content-Security-Policy"))
            {
                response.Headers["Content-Security-Policy"] = "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'";
            }

            // Referrer policy
            if (!response.Headers.ContainsKey("Referrer-Policy"))
            {
                response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            }

            // Remove server information
            response.Headers.Remove("Server");
        }

        private (string method, string path, string clientId, string userAgent) CaptureAccessLogInfo(HttpContext context)
        {
            var clientId = GetClientIdentifier(context);
            var userAgent = context.Request.Headers["User-Agent"].FirstOrDefault() ?? "Unknown";
            var method = context.Request.Method;
            var path = context.Request.Path;

            return (method, path, clientId, userAgent);
        }

        private void LogAccess((string method, string path, string clientId, string userAgent) accessLogInfo, HttpContext context)
        {
            var userId = GetUserIdentifier(context);
            
            // Changed format to avoid potential duplication with external logging configurations
            _logger.LogInformation("User {UserId} accessed {Method} {Path} from {ClientId} ({UserAgent})",
                userId, accessLogInfo.method, accessLogInfo.path, accessLogInfo.clientId, accessLogInfo.userAgent);
        }

        private string GetUserIdentifier(HttpContext context)
        {
            // Try to get the user ID from JWT claims
            if (context.User?.Identity?.IsAuthenticated == true)
            {
                var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(userId))
                {
                    return userId;
                }

                // Fallback to other common claim types
                var userIdClaim = context.User.FindFirst("sub")?.Value ?? 
                                 context.User.FindFirst("userid")?.Value ?? 
                                 context.User.FindFirst("id")?.Value;
                if (!string.IsNullOrEmpty(userIdClaim))
                {
                    return userIdClaim;
                }

                // If we have claims but no user ID, show as authenticated but unknown
                return "authenticated-user";
            }

            // No authentication or anonymous access
            return "anonymous";
        }

        private string GetClientIdentifier(HttpContext context)
        {
            // Try to get the real IP address
            var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrEmpty(forwardedFor))
            {
                return forwardedFor.Split(',')[0].Trim();
            }

            var realIp = context.Request.Headers["X-Real-IP"].FirstOrDefault();
            if (!string.IsNullOrEmpty(realIp))
            {
                return realIp;
            }

            return context.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
        }

        private async Task HandleRateLimitExceededAsync(HttpContext context)
        {
            context.Response.StatusCode = (int)HttpStatusCode.TooManyRequests;
            context.Response.ContentType = "application/json";

            var response = new
            {
                error = new
                {
                    code = "RATE_LIMIT_EXCEEDED",
                    message = "Too many requests. Please try again later.",
                    retryAfter = _options.RateLimitWindowMinutes * 60
                }
            };

            await context.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(response));
        }

        private async Task HandleMaliciousInputAsync(HttpContext context)
        {
            context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
            context.Response.ContentType = "application/json";

            var response = new
            {
                error = new
                {
                    code = "MALICIOUS_INPUT_DETECTED",
                    message = "Request contains potentially malicious content and has been blocked."
                }
            };

            await context.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(response));
        }

        private async Task HandleSecurityErrorAsync(HttpContext context, Exception ex)
        {
            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                context.Response.ContentType = "application/json";

                var response = new
                {
                    error = new
                    {
                        code = "SECURITY_ERROR",
                        message = "A security error occurred while processing your request."
                    }
                };

                await context.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(response));
            }
        }
    }
}