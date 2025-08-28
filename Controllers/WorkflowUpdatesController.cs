using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace sigao.api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class WorkflowUpdatesController : ControllerBase
    {
        // Minimal Server-Sent Events (SSE) stream to satisfy frontend connection
        // Sends periodic heartbeats to keep the connection alive
        [HttpGet("stream")]
        public async Task Stream(CancellationToken cancellationToken)
        {
            Response.Headers.Add("Cache-Control", "no-cache");
            Response.Headers.Add("Connection", "keep-alive");
            Response.Headers.Add("X-Accel-Buffering", "no"); // for proxies like Nginx
            Response.ContentType = "text/event-stream";

            // Initial comment to open the stream deterministically
            await Response.BodyWriter.WriteAsync(Encoding.UTF8.GetBytes(": connected\n\n"), cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);

            // Heartbeat every 15 seconds while connected
            while (!cancellationToken.IsCancellationRequested)
            {
                var nowIso = DateTime.UtcNow.ToString("o");
                var heartbeat = $"event: ping\ndata: {{\"ts\":\"{nowIso}\"}}\n\n";
                await Response.BodyWriter.WriteAsync(Encoding.UTF8.GetBytes(heartbeat), cancellationToken);
                await Response.Body.FlushAsync(cancellationToken);

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(15), cancellationToken);
                }
                catch (TaskCanceledException)
                {
                    break;
                }
            }
        }
    }
}

