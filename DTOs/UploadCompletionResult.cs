namespace SIGAO_API_2.DTOs
{
    public class UploadCompletionResult
    {
        public string ProjectId { get; set; } = string.Empty;
        public int DocumentsCreated { get; set; }
        public long TotalSize { get; set; }
    }
}
