using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Authorization;

namespace SIGAO_API_2.Hubs
{
    [Authorize]
    public class DocumentProgressHub : Hub
    {
        public async Task JoinUploadGroup(string uploadId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"upload-{uploadId}");
        }

        public async Task LeaveUploadGroup(string uploadId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"upload-{uploadId}");
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            // Clean up any group memberships if needed
            await base.OnDisconnectedAsync(exception);
        }
    }
}
