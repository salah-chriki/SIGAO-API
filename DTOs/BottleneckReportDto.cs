namespace sigao.api.DTOs
{
    /// <summary>« Délais et goulets » (Services/BottleneckService): current waits and time spent per stage over a period.</summary>
    public sealed class BottleneckReportDto
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public DateTime GeneratedAt { get; set; }
        /// <summary>Dossiers in the workflow now (up to contractualisation).</summary>
        public int Dossiers { get; set; }
        /// <summary>Stage visits ended in the period, and how many of them come from rebuilt moves.</summary>
        public int Visits { get; set; }
        public int ReconstructedVisits { get; set; }
        public int MinSample { get; set; } = Services.BottleneckService.MinSample;
        public List<BacklogRowDto> Backlog { get; set; } = [];
        public List<OldestDossierDto> Oldest { get; set; } = [];
        public List<StageDurationRowDto> StageDurations { get; set; } = [];
        /// <summary>The same completed visits grouped by who holds the dossier at the stage (a holder may hold several stages).</summary>
        public List<HolderDurationRowDto> HolderDurations { get; set; } = [];
        public List<ReturnRowDto> Returns { get; set; } = [];
        /// <summary>Dossiers returned for corrections at least twice over their life.</summary>
        public int ReworkedDossiers { get; set; }
        public List<TrendRowDto> Trend { get; set; } = [];
    }

    public sealed class DossierRefDto
    {
        public string ProjectId { get; set; } = string.Empty;
        public string? Reference { get; set; }
        public string Title { get; set; } = string.Empty;
        public int WorkingDays { get; set; }
    }

    /// <summary>The dossiers one party holds now.</summary>
    public sealed class BacklogRowDto
    {
        public string Party { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string Kind { get; set; } = string.Empty;
        public int Dossiers { get; set; }
        public int Warning { get; set; }
        public int Critical { get; set; }
        /// <summary>Waits of 0-4, 5-9, 10-19 and 20+ working days (the legal window not counted).</summary>
        public List<int> Buckets { get; set; } = [];
        /// <summary>Working days of all its current waits together.</summary>
        public int AccumulatedDays { get; set; }
        public DossierRefDto? Oldest { get; set; }
    }

    public sealed class OldestDossierDto
    {
        public DossierRefDto Dossier { get; set; } = new();
        public string Stage { get; set; } = string.Empty;
        public string HolderLabel { get; set; } = string.Empty;
        public string HolderKind { get; set; } = string.Empty;
        public string Level { get; set; } = string.Empty;
        public DateTime Since { get; set; }
    }

    public sealed class StageDurationRowDto
    {
        public string Stage { get; set; } = string.Empty;
        public string Holder { get; set; } = string.Empty;
        /// <summary>service, outside or mixed.</summary>
        public string HolderKind { get; set; } = string.Empty;
        /// <summary>Dossiers at the stage now, and their waits together (working days).</summary>
        public int Current { get; set; }
        public int CurrentAccumulatedDays { get; set; }
        /// <summary>Visits ended in the period; null figures below MinSample.</summary>
        public int Completed { get; set; }
        public decimal? Median { get; set; }
        /// <summary>90th percentile, nearest rank: 90 % of the visits lasted this long or less.</summary>
        public int? P90 { get; set; }
        public int? Max { get; set; }
        public int TotalDays { get; set; }
        /// <summary>Share (%) of all the working days of the visits ended in the period.</summary>
        public decimal? Share { get; set; }
        public int Reconstructed { get; set; }
        /// <summary>Every completed visit's working days, ascending: the page draws them (one dot each).</summary>
        public List<int> Values { get; set; } = [];
    }

    public sealed class HolderDurationRowDto
    {
        public string Holder { get; set; } = string.Empty;
        public string HolderKind { get; set; } = string.Empty;
        public List<string> Stages { get; set; } = [];
        public int Completed { get; set; }
        public decimal? Median { get; set; }
        public int? P90 { get; set; }
        public int? Max { get; set; }
        public int TotalDays { get; set; }
        public decimal? Share { get; set; }
        public int Reconstructed { get; set; }
        public List<int> Values { get; set; } = [];
    }

    public sealed class ReturnRowDto
    {
        public string FromStage { get; set; } = string.Empty;
        public string ToStage { get; set; } = string.Empty;
        public string? ReviewerRole { get; set; }
        public string? Reviewer { get; set; }
        public int Count { get; set; }
    }

    public sealed class TrendRowDto
    {
        /// <summary>yyyy-MM: month of arrival at contractualisation.</summary>
        public string Month { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal? Median { get; set; }
        public int Max { get; set; }
    }
}
