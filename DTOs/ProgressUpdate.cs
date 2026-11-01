namespace SIGAO_API_2.DTOs
{
    public class ProgressUpdate
    {
        public long Loaded { get; set; }
        public long Total { get; set; }
        public int Percentage { get; set; }
        public string? CurrentFile { get; set; }
        public int CompletedFiles { get; set; }
        public int TotalFiles { get; set; }
    }
}
