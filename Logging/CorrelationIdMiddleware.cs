using System.Diagnostics;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Serilog.Context;

namespace sigao.api.Logging
{
    /// <summary>
    /// Gives every request one id that ties together its log events, its error response ("requestId"), its audit
    /// rows (AuditLog.RequestId) and the front end's own logs.
    ///
    /// The id comes from the caller's X-Correlation-ID header when it is well formed (the Next.js server forwards
    /// it), else from the W3C trace id of the request, else a new GUID. It is echoed in the response header and
    /// replaces HttpContext.TraceIdentifier, which the error bodies and the audit trail already carry.
    /// </summary>
    public sealed partial class CorrelationIdMiddleware(RequestDelegate next)
    {
        public const string HeaderName = "X-Correlation-ID";
        public const string PropertyName = "CorrelationId";

        // Only short, plain ids are trusted from the outside: anything else could inject text into the logs
        [GeneratedRegex("^[A-Za-z0-9._:-]{8,64}$", RegexOptions.CultureInvariant)]
        private static partial Regex ValidId();

        public async Task InvokeAsync(HttpContext context)
        {
            var correlationId = Resolve(context);
            context.TraceIdentifier = correlationId;
            context.Response.OnStarting(() =>
            {
                context.Response.Headers[HeaderName] = correlationId;
                return Task.CompletedTask;
            });

            using (LogContext.PushProperty(PropertyName, correlationId))
            {
                await next(context);
            }
        }

        public static string Resolve(HttpContext context)
        {
            var incoming = context.Request.Headers[HeaderName].ToString();
            if (!string.IsNullOrEmpty(incoming) && ValidId().IsMatch(incoming))
                return incoming;
            var traceId = Activity.Current?.TraceId.ToHexString();
            return string.IsNullOrEmpty(traceId) || traceId.All(c => c == '0') ? Guid.NewGuid().ToString("N") : traceId;
        }
    }

    /// <summary>
    /// After authentication: adds the caller's user id and role to every log event of the request, so a support
    /// agent can follow one user's actions without each call site repeating them.
    /// </summary>
    public sealed class UserLogContextMiddleware(RequestDelegate next)
    {
        public async Task InvokeAsync(HttpContext context)
        {
            var user = context.User;
            if (user.Identity?.IsAuthenticated != true)
            {
                await next(context);
                return;
            }

            using (LogContext.PushProperty("UserId", user.FindFirst(ClaimTypes.NameIdentifier)?.Value))
            using (LogContext.PushProperty("UserRole", user.FindFirst(ClaimTypes.Role)?.Value))
            {
                await next(context);
            }
        }
    }
}
