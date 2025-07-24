using Serilog.Core;
using Serilog.Events;
using Microsoft.AspNetCore.Http;

namespace SIGAO_API.Extensions.SerilogEnrichers
{
    public class UserEnricher : ILogEventEnricher
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public UserEnricher(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
        {
            var context = _httpContextAccessor.HttpContext;
            var userId = context?.User?.Identity?.Name ?? "Anonymous";
            var requestId = context?.TraceIdentifier ?? string.Empty;

            logEvent.AddOrUpdateProperty(propertyFactory.CreateProperty("UserId", userId));
            logEvent.AddOrUpdateProperty(propertyFactory.CreateProperty("RequestId", requestId));
        }
    }
}
