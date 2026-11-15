using Xunit.Abstractions;
using sigao.api.Models;
using sigao.api.Utilities;

namespace Sigao.Api.Tests.Projects;

/// <summary>
/// « Jours fériés » rework: the estimate of the religious holidays, backtested against the first day actually observed
/// in Morocco, and working-day deadlines worked out by hand across real holidays.
///
/// Observed dates: timeanddate.com/holidays/morocco/2021…2026 (read 2026-11-15); the 2026 dates match the Habous
/// communiqués relayed by MAP / Médias24 (Fitr 20/03, Adha 27/05, Mawlid 25/08). One correction: timeanddate lists
/// Aïd al-Fitr 2022 on 2 May, the day Saudi Arabia celebrated it; Morocco celebrated it on Tuesday 3 May 2022
/// (Ramadan started there on 3 April and lasted 30 days).
/// </summary>
public class MoroccoHolidaysTests(ITestOutputHelper output)
{
    public static readonly (int Year, string Key, DateTime Observed)[] Observed =
    [
        (2021, "AID_AL_FITR", new(2021, 5, 13)), (2021, "AID_AL_ADHA", new(2021, 7, 21)), (2021, "MOHARRAM", new(2021, 8, 10)), (2021, "AID_AL_MAWLID", new(2021, 10, 19)),
        (2022, "AID_AL_FITR", new(2022, 5, 3)), (2022, "AID_AL_ADHA", new(2022, 7, 10)), (2022, "MOHARRAM", new(2022, 7, 30)), (2022, "AID_AL_MAWLID", new(2022, 10, 9)),
        (2023, "AID_AL_FITR", new(2023, 4, 22)), (2023, "AID_AL_ADHA", new(2023, 6, 29)), (2023, "MOHARRAM", new(2023, 7, 19)), (2023, "AID_AL_MAWLID", new(2023, 9, 28)),
        (2024, "AID_AL_FITR", new(2024, 4, 10)), (2024, "AID_AL_ADHA", new(2024, 6, 17)), (2024, "MOHARRAM", new(2024, 7, 7)), (2024, "AID_AL_MAWLID", new(2024, 9, 16)),
        (2025, "AID_AL_FITR", new(2025, 3, 31)), (2025, "AID_AL_ADHA", new(2025, 6, 7)), (2025, "MOHARRAM", new(2025, 6, 27)), (2025, "AID_AL_MAWLID", new(2025, 9, 5)),
        (2026, "AID_AL_FITR", new(2026, 3, 20)), (2026, "AID_AL_ADHA", new(2026, 5, 27)), (2026, "MOHARRAM", new(2026, 6, 17)), (2026, "AID_AL_MAWLID", new(2026, 8, 25)),
    ];

    private static List<(int Year, string Key, DateTime Observed, DateTime UmAlQura, int Miss)> Misses(int offset) =>
        [.. Observed.Select(o =>
        {
            var uaq = MoroccoHolidays.UmAlQuraDates(o.Key, o.Year).Single().UmAlQura;
            return (o.Year, o.Key, o.Observed, uaq, (o.Observed - uaq.AddDays(offset)).Days);
        })];

    [Fact]
    public void The_estimate_is_within_one_day_of_every_observed_date_and_the_offset_is_the_best_one()
    {
        var chosen = Misses(MoroccoHolidays.MoroccoOffsetDays);
        foreach (var m in chosen)
            output.WriteLine($"{m.Year} {m.Key,-14} observé {m.Observed:yyyy-MM-dd}  Umm al-Qura {m.UmAlQura:yyyy-MM-dd}  écart estimation {m.Miss:+0;-0;0}");
        foreach (var offset in new[] { -1, 0, 1, 2 })
        {
            var ms = Misses(offset);
            output.WriteLine($"offset {offset:+0;-0;0}: exact {ms.Count(m => m.Miss == 0)}/{ms.Count}, max |écart| {ms.Max(m => Math.Abs(m.Miss))}");
        }

        Assert.All(chosen, m => Assert.InRange(m.Miss, -1, 1));
        var exact = chosen.Count(m => m.Miss == 0);
        foreach (var offset in new[] { -1, 0, 2 })
            Assert.True(Misses(offset).Count(m => m.Miss == 0) <= exact, $"offset {offset} would be closer more often");
    }

    [Fact]
    public void A_year_proposes_the_fixed_list_and_the_religious_days_as_estimates()
    {
        var y2026 = MoroccoHolidays.For(2026);
        // 11 fixed (Amazigh new year since 2024, Unity day since 2026) + Fitr 2 + Adha 2 + Moharram 1 + Mawlid 2
        Assert.Equal(18, y2026.Count);
        Assert.Contains(y2026, d => d.Date == new DateTime(2026, 10, 31) && d.Kind == HolidayKinds.Fixed);
        Assert.Equal(17, MoroccoHolidays.For(2025).Count); // no Unity day yet
        Assert.Equal(16, MoroccoHolidays.For(2023).Count); // no Amazigh new year yet
        Assert.All(y2026.Where(d => d.Kind == HolidayKinds.Religious), d => Assert.True(d.Estimated));
        Assert.All(y2026.Where(d => d.Kind == HolidayKinds.Fixed), d => Assert.False(d.Estimated));
        // the two days of a feast share a group and follow each other
        var fitr = y2026.Where(d => d.GroupKey.StartsWith("AID_AL_FITR:", StringComparison.Ordinal)).OrderBy(d => d.DayIndex).ToList();
        Assert.Equal(2, fitr.Count);
        Assert.Equal(fitr[0].Date.AddDays(1), fitr[1].Date);
        Assert.Equal(y2026.Count, y2026.Select(d => (d.GroupKey, d.DayIndex)).Distinct().Count());
    }

    /// <summary>
    /// Five deadlines counted by hand on a calendar, with the 2026 holidays as observed (Fitr 20–21/03, Fête du travail
    /// 01/05, Adha 27–28/05, Moharram 17/06, Fête du trône 30/07). Rule (WorkingDays): the days after the start, up to
    /// and including the end, that are not a Saturday, a Sunday or a holiday.
    /// </summary>
    [Fact]
    public void Working_day_deadlines_match_the_hand_count()
    {
        var calendar = new WorkingDays([
            new(2026, 3, 20), new(2026, 3, 21), new(2026, 5, 1), new(2026, 5, 27), new(2026, 5, 28),
            new(2026, 6, 17), new(2026, 7, 30)]);

        // 1. Arrived Wed 18/03, 7 working days: Thu 19, (Fri 20 Fitr, Sat 21, Sun 22), Mon 23, Tue 24, Wed 25, Thu 26, Fri 27, Mon 30 → Mon 30/03
        Assert.Equal(new DateTime(2026, 3, 30), calendar.AddWorkingDays(new(2026, 3, 18), 7));
        // 2. Arrived Mon 25/05, 16 working days: Tue 26 (1), (Wed 27, Thu 28 Adha), Fri 29 (2), Mon 1/6 … Fri 5 (3–7),
        //    Mon 8 … Fri 12 (8–12), Mon 15 (13), Tue 16 (14), (Wed 17 Moharram), Thu 18 (15), Fri 19 (16) → Fri 19/06
        Assert.Equal(new DateTime(2026, 6, 19), calendar.AddWorkingDays(new(2026, 5, 25), 16));
        // 3. Arrived Thu 30/04, 1 working day: (Fri 1/5 Fête du travail, weekend) → Mon 04/05
        Assert.Equal(new DateTime(2026, 5, 4), calendar.AddWorkingDays(new(2026, 4, 30), 1));
        // 4. Arrived Mon 27/07, waited until Mon 03/08: Tue 28, Wed 29, (Thu 30 Trône), Fri 31, Mon 3 → 4 working days, 7 calendar days
        Assert.Equal(4, calendar.Between(new(2026, 7, 27), new(2026, 8, 3)));
        Assert.Equal(7, WorkingDays.CalendarDays(new(2026, 7, 27), new(2026, 8, 3)));
        // 5. Arrived Thu 19/03, seen Tue 24/03: (Fri 20 Fitr, Sat, Sun), Mon 23, Tue 24 → 2; without the holiday it would be 3
        Assert.Equal(2, calendar.Between(new(2026, 3, 19), new(2026, 3, 24)));
        Assert.Equal(3, WorkingDays.WeekendsOnly.Between(new(2026, 3, 19), new(2026, 3, 24)));
    }
}
