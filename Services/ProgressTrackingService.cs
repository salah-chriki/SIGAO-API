using Microsoft.AspNetCore.SignalR;
using SIGAO_API_2.DTOs;
using SIGAO_API_2.Hubs;
using SIGAO_API_2.Interfaces;
using System.Collections.Concurrent;

namespace SIGAO_API_2.Services
{
    public class ProgressTrackingService : IProgressTrackingService
    {
        private readonly IHubContext<DocumentProgressHub> _hubContext;
        private readonly ILogger<ProgressTrackingService> _logger;
        private readonly ConcurrentDictionary<string, UploadSession> _activeSessions;

        public ProgressTrackingService(
            IHubContext<DocumentProgressHub> hubContext,
            ILogger<ProgressTrackingService> logger)
        {
            _hubContext = hubContext;
            _logger = logger;
            _activeSessions = new ConcurrentDictionary<string, UploadSession>();
        }

        public async Task<string> StartUploadTrackingAsync(string userId)
        {
            var uploadId = Guid.NewGuid().ToString();
            var session = new UploadSession
            {
                UploadId = uploadId,
                UserId = userId,
                StartTime = DateTime.UtcNow,
                Status = "started"
            };

            _activeSessions.TryAdd(uploadId, session);

            await _hubContext.Clients.Group($"upload-{uploadId}")
                .SendAsync("UploadStarted", new
                {
                    type = "upload_started",
                    uploadId,
                    timestamp = DateTime.UtcNow
                });

            _logger.LogInformation("Started upload tracking for user {UserId} with upload ID {UploadId}", 
                userId, uploadId);

            return uploadId;
        }

        public async Task UpdateProgressAsync(string uploadId, ProgressUpdate update)
        {
            if (!_activeSessions.TryGetValue(uploadId, out var session))
            {
                _logger.LogWarning("Attempted to update progress for non-existent upload session {UploadId}", uploadId);
                return;
            }

            session.LastUpdate = DateTime.UtcNow;
            session.Status = "uploading";

            await _hubContext.Clients.Group($"upload-{uploadId}")
                .SendAsync("ProgressUpdate", new
                {
                    type = "progress",
                    uploadId,
                    progress = update,
                    timestamp = DateTime.UtcNow
                });

            _logger.LogDebug("Updated progress for upload {UploadId}: {Percentage}% ({Loaded}/{Total} bytes)", 
                uploadId, update.Percentage, update.Loaded, update.Total);
        }

        public async Task CompleteUploadAsync(string uploadId, UploadCompletionResult result)
        {
            if (_activeSessions.TryRemove(uploadId, out var session))
            {
                session.Status = "completed";
                session.EndTime = DateTime.UtcNow;

                await _hubContext.Clients.Group($"upload-{uploadId}")
                    .SendAsync("UploadCompleted", new
                    {
                        type = "upload_completed",
                        uploadId,
                        result,
                        timestamp = DateTime.UtcNow
                    });

                _logger.LogInformation("Completed upload tracking for upload {UploadId}. Created {DocumentCount} documents, total size {TotalSize} bytes", 
                    uploadId, result.DocumentsCreated, result.TotalSize);
            }
            else
            {
                _logger.LogWarning("Attempted to complete non-existent upload session {UploadId}", uploadId);
            }
        }

        public async Task ReportErrorAsync(string uploadId, UploadError error)
        {
            if (_activeSessions.TryGetValue(uploadId, out var session))
            {
                session.Status = "error";
                session.LastUpdate = DateTime.UtcNow;

                await _hubContext.Clients.Group($"upload-{uploadId}")
                    .SendAsync("UploadError", new
                    {
                        type = "upload_error",
                        uploadId,
                        error,
                        timestamp = DateTime.UtcNow
                    });

                _logger.LogError("Upload error for upload {UploadId}: {ErrorCode} - {Message}", 
                    uploadId, error.ErrorCode, error.Message);
            }
            else
            {
                _logger.LogWarning("Attempted to report error for non-existent upload session {UploadId}", uploadId);
            }
        }

        private class UploadSession
        {
            public string UploadId { get; set; } = string.Empty;
            public string UserId { get; set; } = string.Empty;
            public DateTime StartTime { get; set; }
            public DateTime? EndTime { get; set; }
            public DateTime LastUpdate { get; set; }
            public string Status { get; set; } = string.Empty;
        }
    }
}