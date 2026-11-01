using SIGAO_API_2.DTOs;

namespace SIGAO_API_2.Interfaces
{
    public interface IProgressTrackingService
    {
        Task<string> StartUploadTrackingAsync(string userId);
        Task UpdateProgressAsync(string uploadId, ProgressUpdate update);
        Task CompleteUploadAsync(string uploadId, UploadCompletionResult result);
        Task ReportErrorAsync(string uploadId, UploadError error);
    }
}
