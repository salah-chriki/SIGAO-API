using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Http.Extensions;
using Serilog.Context;

namespace sigao.api.Middleware
{
    public class RequestLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<RequestLoggingMiddleware> _logger;

        public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var sw = Stopwatch.StartNew();
            var requestId = Activity.Current?.Id ?? context.TraceIdentifier;
            var userId = context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous";

            using (LogContext.PushProperty("RequestId", requestId))
            using (LogContext.PushProperty("UserId", userId))
            {
                try
                {
                    _logger.LogInformation(
                        "HTTP {RequestMethod} {RequestPath} started - Query: {QueryString} Body Size: {ContentLength}",
                        context.Request.Method,
                        context.Request.Path,
                        context.Request.QueryString,
                        context.Request.ContentLength);

                    await _next(context);

                    sw.Stop();
                    _logger.LogInformation(
                        "HTTP {RequestMethod} {RequestPath} completed with {StatusCode} in {ElapsedMilliseconds}ms",
                        context.Request.Method,
                        context.Request.Path,
                        context.Response.StatusCode,
                        sw.ElapsedMilliseconds);
                }
                catch (Exception ex)
                {
                    sw.Stop();
                    _logger.LogError(
                        ex,
                        "HTTP {RequestMethod} {RequestPath} failed with {ExceptionType}: {ExceptionMessage} after {ElapsedMilliseconds}ms",
                        context.Request.Method,
                        context.Request.Path,
                        ex.GetType().Name,
                        ex.Message,
                        sw.ElapsedMilliseconds);
                    throw;
                }
            }
        }
    }

    public static class RequestLoggingMiddlewareExtensions
    {
        public static IApplicationBuilder UseRequestLogging(this IApplicationBuilder app)
        {
            return app.UseMiddleware<RequestLoggingMiddleware>();
        }
    }
}
