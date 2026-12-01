using System.Globalization;
using sigao.api.Models;

namespace sigao.api.Utilities
{
    /// <summary>One day the calendar proposes for a year: a fixed holiday (date set by law) or the estimate of a religious one.</summary>
    public sealed record HolidayProposal(string GroupKey, int DayIndex, DateTime Date, string Label, string Kind, bool Estimated, string Source);

    /// <summary>
    /// The Moroccan public holidays of a year, as the working-day calendar needs them (« Jours fériés » rework).
    ///
    /// - Fixed holidays: the legal list, every year on the same day. The Amazigh new year (14 January) counts from 2024
    ///   and the Unity day (31 October, Aïd al-Wahda) from 2026, the years they became paid public holidays.
    /// - Religious holidays: Aïd al-Fitr (1–2 Chawwal), Aïd al-Adha (10–11 Dhou al-Hijja), 1er Moharram (one day) and
    ///   Aïd al-Mawlid (12–13 Rabii al-Awal). Their real date is set by the Ministère des Habous after the moon is sighted,
    ///   usually the evening before, so no source can know it in advance. They are estimated from the Umm al-Qura
    ///   calendar shifted by <see cref="MoroccoOffsetDays"/> and stay « provisoire » until the functional administrator
    ///   confirms the announced date (WorkCalendarService).
    ///
    /// The offset was chosen by a backtest against the dates actually observed in Morocco in 2021–2026
    /// (tests Projects/MoroccoHolidaysTests.cs): +1 day gives the exact date 16 times out of 24; the 8 misses are all
    /// one day late (Morocco celebrated the day before the estimate). Offset 0 is exact 8 times; −1 and +2 never.
    /// So a provisional date is either right or one day too late, never early: the screens say so.
    /// </summary>
    public static class MoroccoHolidays
    {
        /// <summary>Morocco sights the moon itself and usually starts a month one day after the Umm al-Qura calendar.</summary>
        public const int MoroccoOffsetDays = 1;

        public const string LegalSource = "Liste légale des jours fériés (date fixe)";
        public const string EstimateSource = "Estimation (calendrier Umm al-Qura + 1 jour), à confirmer par l’annonce du ministère des Habous";

        private sealed record Fixed(string Key, int Month, int Day, string Label, int FromYear = 1);
        private sealed record Religious(string Key, int HijriMonth, int HijriDay, int Days, string Label);

        private static readonly Fixed[] FixedHolidays =
        [
            new("NOUVEL_AN", 1, 1, "Nouvel an"),
            new("MANIFESTE", 1, 11, "Présentation du Manifeste de l’indépendance"),
            new("NOUVEL_AN_AMAZIGH", 1, 14, "Nouvel an amazigh", 2024),
            new("FETE_TRAVAIL", 5, 1, "Fête du travail"),
            new("FETE_TRONE", 7, 30, "Fête du trône"),
            new("OUED_EDDAHAB", 8, 14, "Allégeance de Oued Eddahab"),
            new("REVOLUTION", 8, 20, "Révolution du roi et du peuple"),
            new("JEUNESSE", 8, 21, "Fête de la jeunesse"),
            new("UNITE", 10, 31, "Fête de l’unité", 2026),
            new("MARCHE_VERTE", 11, 6, "Marche verte"),
            new("INDEPENDANCE", 11, 18, "Fête de l’indépendance"),
        ];

        private static readonly Religious[] ReligiousHolidays =
        [
            new("AID_AL_FITR", 10, 1, 2, "Aïd al-Fitr"),
            new("AID_AL_ADHA", 12, 10, 2, "Aïd al-Adha"),
            new("MOHARRAM", 1, 1, 1, "1er Moharram"),
            new("AID_AL_MAWLID", 3, 12, 2, "Aïd al-Mawlid"),
        ];

        private static readonly UmAlQuraCalendar Hijri = new();

        /// <summary>The first day of a religious holiday falling in a Gregorian year, by its key; several when a Hijri year repeats it.</summary>
        public static IEnumerable<(int HijriYear, DateTime UmAlQura)> UmAlQuraDates(string key, int year)
        {
            var holiday = ReligiousHolidays.Single(h => h.Key == key);
            var first = Hijri.GetYear(new DateTime(year, 1, 1)) - 1;
            for (var hy = first; hy <= first + 2; hy++)
            {
                var day = Hijri.ToDateTime(hy, holiday.HijriMonth, holiday.HijriDay, 0, 0, 0, 0);
                if (day.Year == year) yield return (hy, day);
            }
        }

        /// <summary>The estimated first day of a religious holiday in Morocco (Umm al-Qura + offset).</summary>
        public static IEnumerable<(int HijriYear, DateTime Date)> Estimate(string key, int year) =>
            UmAlQuraDates(key, year).Select(d => (d.HijriYear, d.UmAlQura.AddDays(MoroccoOffsetDays)));

        public static IReadOnlyList<string> ReligiousKeys => [.. ReligiousHolidays.Select(h => h.Key)];

        /// <summary>Every day the calendar proposes for the year, in date order.</summary>
        public static IReadOnlyList<HolidayProposal> For(int year)
        {
            if (year < 1950 || year > 2070) throw new ArgumentOutOfRangeException(nameof(year), "Année hors du calendrier pris en charge (1950–2070).");
            var days = new List<HolidayProposal>();
            days.AddRange(FixedHolidays.Where(f => year >= f.FromYear).Select(f =>
                new HolidayProposal($"{f.Key}:{year}", 1, new DateTime(year, f.Month, f.Day), f.Label, HolidayKinds.Fixed, false, LegalSource)));
            days.AddRange(
                from r in ReligiousHolidays
                from e in Estimate(r.Key, year)
                from i in Enumerable.Range(0, r.Days)
                select new HolidayProposal($"{r.Key}:{e.HijriYear}", i + 1, e.Date.AddDays(i),
                    r.Days > 1 ? $"{r.Label} ({(i == 0 ? "1er" : "2e")} jour)" : r.Label,
                    HolidayKinds.Religious, true, EstimateSource));
            return [.. days.OrderBy(d => d.Date).ThenBy(d => d.GroupKey, StringComparer.Ordinal)];
        }
    }
}
