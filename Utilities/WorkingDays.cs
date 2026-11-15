namespace sigao.api.Utilities
{
    /// <summary>
    /// Durations in days, the one rule every screen uses (business-alignment plan, phase 3). SIGAO-3 src/lib/working-days.ts
    /// applies the same rule; the tests of both run the same cases.
    ///
    /// - A duration runs from a start day to an end day, both as calendar days in Morocco (the time of day is ignored).
    /// - Calendar days: end − start.
    /// - Working days: the days after the start, up to and including the end, that are not a Saturday, a Sunday or a
    ///   holiday. Arrived on Monday, seen on Tuesday: 1 working day. Arrived on Friday, seen on Monday: 1.
    /// - An end before the start counts 0.
    /// Service waits are shown in working days; legal periods (the bid window) in calendar days.
    /// </summary>
    public sealed class WorkingDays
    {
        private readonly HashSet<DateTime> _holidays;
        private readonly HashSet<DateTime> _provisional;

        /// <param name="holidays">Every holiday, confirmed or not: a provisional one counts (it is the best estimate).</param>
        /// <param name="provisional">The holidays among them whose date is still an estimate.</param>
        public WorkingDays(IEnumerable<DateTime> holidays, IEnumerable<DateTime>? provisional = null)
        {
            _holidays = holidays.Select(d => d.Date).ToHashSet();
            _provisional = (provisional ?? []).Select(d => d.Date).ToHashSet();
        }

        /// <summary>A provisional holiday falls after `start`, up to and including `end`: a count over that span may move by a day.</summary>
        public bool HasProvisionalBetween(DateTime start, DateTime end) =>
            _provisional.Any(d => d > start.Date && d <= end.Date);

        public static readonly WorkingDays WeekendsOnly = new([]);

        public IReadOnlyCollection<DateTime> Holidays => _holidays;

        public bool IsWorkingDay(DateTime day) =>
            day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && !_holidays.Contains(day.Date);

        public static int CalendarDays(DateTime start, DateTime end) => Math.Max(0, (end.Date - start.Date).Days);

        public int Between(DateTime start, DateTime end)
        {
            var from = start.Date;
            var to = end.Date;
            if (to <= from) return 0;

            // whole weeks first (5 working days each), then the remaining days one by one; holidays inside the span
            // that fall on a weekday are taken off once
            var total = (to - from).Days;
            var weeks = total / 7;
            var count = weeks * 5;
            for (var day = from.AddDays(weeks * 7 + 1); day <= to; day = day.AddDays(1))
                if (day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)) count++;
            foreach (var holiday in _holidays)
                if (holiday > from && holiday <= to && holiday.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)) count--;
            return count;
        }

        /// <summary>The day `days` working days after `start` (a deadline counted in working days).</summary>
        public DateTime AddWorkingDays(DateTime start, int days)
        {
            var day = start.Date;
            while (days > 0)
            {
                day = day.AddDays(1);
                if (IsWorkingDay(day)) days--;
            }
            return day;
        }
    }
}
