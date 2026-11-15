using System.Net.Http.Json;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Utilities;

namespace sigao.api.Services
{
    /// <summary>A dossier whose current wait changes with a holiday change: its count, its level and when it turns late.</summary>
    public sealed record HolidayImpactRowDto(string ProjectId, string? Reference, string Title, string Stage, string Holder,
        int WorkingDaysBefore, int WorkingDaysAfter, string LevelBefore, string LevelAfter,
        DateTime WarningBefore, DateTime WarningAfter, DateTime CriticalBefore, DateTime CriticalAfter);

    /// <summary>What a holiday change did to the dossiers in progress (« les dossiers qui bougent »).</summary>
    public sealed record HolidayImpactDto(int Checked, IReadOnlyList<HolidayImpactRowDto> Moved);

    public sealed record HolidayChangeDto<T>(T Result, HolidayImpactDto Impact);

    public interface IHolidayImpactService
    {
        /// <summary>Runs a calendar change and says which dossiers in progress it moves.</summary>
        Task<HolidayChangeDto<T>> TrackAsync<T>(Func<Task<T>> change);
    }

    /// <summary>
    /// The waits are computed live from the calendar, so a holiday change takes effect at once everywhere. This says
    /// which dossiers it moved: every current wait of a dossier in the workflow (legal windows aside, they run in
    /// calendar days) is computed with the calendar before and after the change, and the ones whose working-day count,
    /// level or late dates change are listed. Over all dossiers: only the administrators change the calendar.
    /// </summary>
    public class HolidayImpactService(IProjectRepository projects, IDossierHoldService holds, IWorkCalendarService calendar)
        : IHolidayImpactService
    {
        private sealed record Snapshot(Dictionary<string, FollowUpDto> FollowUps, WorkingDays Calendar);

        public async Task<HolidayChangeDto<T>> TrackAsync<T>(Func<Task<T>> change)
        {
            var rows = (await projects.GetSummaryRowsAsync(null))
                .Where(r => r.DaoId != null && BottleneckService.Stages.Contains(r.DaoStage)).ToList();
            var before = new Snapshot(await holds.ComputeForRowsAsync(rows), await calendar.GetWorkingDaysAsync());
            var result = await change();
            // the calendar service dropped its cached calendar on save: this reads the new one
            var after = new Snapshot(await holds.ComputeForRowsAsync(rows), await calendar.GetWorkingDaysAsync());
            var byId = rows.ToDictionary(r => r.Id);

            var moved = new List<HolidayImpactRowDto>();
            foreach (var (projectId, followUp) in after.FollowUps)
            {
                if (!before.FollowUps.TryGetValue(projectId, out var old)) continue;
                foreach (var hold in followUp.Holders.Where(h => h.Kind != DossierHold.Kinds.Legal))
                {
                    var prior = old.Holders.FirstOrDefault(h => h.Party == hold.Party && h.Step == hold.Step);
                    if (prior == null) continue;
                    var row = new HolidayImpactRowDto(projectId, byId[projectId].DaoReference,
                        string.IsNullOrWhiteSpace(byId[projectId].DaoTitle) ? "Sans titre" : byId[projectId].DaoTitle!,
                        byId[projectId].DaoStage!, hold.Label,
                        prior.WorkingDays, hold.WorkingDays, prior.Level, hold.Level,
                        before.Calendar.AddWorkingDays(prior.Since, prior.WarningDays), after.Calendar.AddWorkingDays(hold.Since, hold.WarningDays),
                        before.Calendar.AddWorkingDays(prior.Since, prior.CriticalDays), after.Calendar.AddWorkingDays(hold.Since, hold.CriticalDays));
                    if (row.WorkingDaysBefore != row.WorkingDaysAfter || row.LevelBefore != row.LevelAfter
                        || row.WarningBefore != row.WarningAfter || row.CriticalBefore != row.CriticalAfter)
                    {
                        moved.Add(row);
                    }
                }
            }
            return new HolidayChangeDto<T>(result, new HolidayImpactDto(after.FollowUps.Count,
                [.. moved.OrderByDescending(m => m.LevelBefore != m.LevelAfter).ThenByDescending(m => m.WorkingDaysAfter)]));
        }
    }

    public interface IExternalHolidaySource
    {
        bool Enabled { get; }
        string? Name { get; }
        /// <summary>The holidays an outside service lists for Morocco that year; an error message when it cannot be read.</summary>
        Task<(IReadOnlyList<ExternalHolidayDto> Days, string? Error)> GetAsync(int year, CancellationToken cancellationToken);
    }

    /// <summary>
    /// An outside list of Moroccan holidays (Nager.Date by default), shown only as a second opinion beside the proposal:
    /// nothing is ever imported from it. Off unless WorkCalendar:ExternalHolidaysUrl is set (a server of the
    /// administration may not reach the internet), e.g. « https://date.nager.at/api/v3/PublicHolidays/{0}/MA ».
    /// </summary>
    public class ExternalHolidaySource(IHttpClientFactory httpClientFactory, IConfiguration configuration, ILogger<ExternalHolidaySource> logger)
        : IExternalHolidaySource
    {
        public const string ClientName = "external-holidays";
        private readonly string? _url = configuration["WorkCalendar:ExternalHolidaysUrl"];

        public bool Enabled => !string.IsNullOrWhiteSpace(_url);
        public string? Name => Enabled && Uri.TryCreate(string.Format(System.Globalization.CultureInfo.InvariantCulture, _url!, 2000), UriKind.Absolute, out var uri) ? uri.Host : null;

        private sealed record NagerHoliday(DateTime Date, string? LocalName, string? Name);

        public async Task<(IReadOnlyList<ExternalHolidayDto> Days, string? Error)> GetAsync(int year, CancellationToken cancellationToken)
        {
            if (!Enabled) return ([], null);
            try
            {
                var client = httpClientFactory.CreateClient(ClientName);
                var url = string.Format(System.Globalization.CultureInfo.InvariantCulture, _url!, year);
                var days = await client.GetFromJsonAsync<List<NagerHoliday>>(url, cancellationToken) ?? [];
                return ([.. days.Select(d => new ExternalHolidayDto(d.Date.Date, d.LocalName ?? d.Name ?? "", false)).OrderBy(d => d.Date)], null);
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException or NotSupportedException)
            {
                logger.LogWarning(e, "External holiday list unavailable for {Year}", year);
                return ([], "La liste extérieure n’a pas pu être lue.");
            }
        }
    }
}
