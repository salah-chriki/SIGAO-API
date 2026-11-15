namespace sigao.api.Models
{
    /// <summary>
    /// A public holiday (jour férié), maintained by the functional administrator. Service waits are counted in working
    /// days: Saturdays, Sundays and these days are not counted. Legal periods stay in calendar days.
    /// </summary>
    public class Holiday : BaseEntity
    {
        /// <summary>The calendar day (time ignored).</summary>
        public DateTime Date { get; set; }
        public string Label { get; set; } = string.Empty;
        public string? UpdatedById { get; set; }

        /// <summary>fixed (date set by law every year), religious (Hijri date, moon sighting) or other (added by hand).</summary>
        public string Kind { get; set; } = HolidayKinds.Other;

        /// <summary>
        /// confirmed, or provisional: a religious holiday estimated from the Umm al-Qura calendar until the Ministère
        /// des Habous announces it. Provisional days already count as holidays (the best estimate), and the screens say so.
        /// </summary>
        public string Status { get; set; } = HolidayStatuses.Confirmed;

        /// <summary>Where the date comes from (the legal list, a Habous communiqué, …): required to confirm a date.</summary>
        public string? Source { get; set; }

        /// <summary>The holiday the day belongs to, e.g. « AID_AL_FITR:1447 »: its days move together. Null for a day added by hand.</summary>
        public string? GroupKey { get; set; }

        /// <summary>1 for the first day of the holiday, 2 for the second.</summary>
        public int DayIndex { get; set; } = 1;

        /// <summary>The date the Umm al-Qura estimate gave, kept after confirmation to measure the estimate.</summary>
        public DateTime? EstimatedDate { get; set; }

        public DateTime? ConfirmedAt { get; set; }
        public string? ConfirmedById { get; set; }
    }

    public static class HolidayKinds
    {
        public const string Fixed = "fixed";
        public const string Religious = "religious";
        public const string Other = "other";
    }

    public static class HolidayStatuses
    {
        public const string Confirmed = "confirmed";
        public const string Provisional = "provisional";
    }

    /// <summary>
    /// How long a dossier may wait at a stage before it is flagged, in working days, set by the functional
    /// administrator. A stage without a row uses the defaults (WorkCalendarDefaults), which the screens label as such.
    /// </summary>
    public class StageThreshold : BaseEntity
    {
        public string Stage { get; set; } = string.Empty;
        /// <summary>From this many working days: « attente longue » (warning).</summary>
        public int WarningDays { get; set; }
        /// <summary>From this many working days: « bloqué » (critical).</summary>
        public int CriticalDays { get; set; }
        public string? UpdatedById { get; set; }
    }

    public static class WorkCalendarDefaults
    {
        /// <summary>Default thresholds, in working days, for a stage the functional administrator has not configured.</summary>
        public const int WarningDays = 7;
        public const int CriticalDays = 14;
    }
}
