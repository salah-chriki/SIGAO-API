namespace SIGAO_API_2.DTOs
{
    public class UploadError
    {
        public string ErrorCode { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string? FileName { get; set; }
        public Dictionary<string, object>? AdditionalInfo { get; set; }
    }
}
