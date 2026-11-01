namespace sigao.api.Models
{
    public class FileStorageResult
    {
        public bool Success { get; set; }
        public string? FilePath { get; set; }
        public string? FileName { get; set; }
        public string? ErrorMessage { get; set; }
        public string? ErrorCode { get; set; }
        public long FileSize { get; set; }
    }
}
