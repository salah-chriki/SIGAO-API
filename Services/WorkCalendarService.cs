using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using sigao.api.Data;
using sigao.api.Models;
using sigao.api.Utilities;

namespace sigao.api.Services
{
    /// <summary>A holiday as the screens show it: where its date comes from and whether it is still an estimate.</summary>
    public sealed record HolidayDto(string Id, DateTime Date, string Label, string Kind, string Status, string? Source,
        string? GroupKey, int DayIndex, DateTime? EstimatedDate, DateTime? ConfirmedAt)
    {
        public static HolidayDto From(Holiday h) =>
            new(h.Id, h.Date, h.Label, h.Kind, h.Status, h.Source, h.GroupKey, h.DayIndex, h.EstimatedDate, h.ConfirmedAt);
    }

    /// <summary>
    /// Confirm or move a holiday: the date announced and where it was announced. A day of a holiday group (the two days
    /// of an Aïd) moves its whole group by the same number of days.
    /// </summary>
    public sealed class ConfirmHolidayRequest
    {
        public DateTime Date { get; set; }
        public string Source { get; set; } = string.Empty;
    }

    /// <summary>
    /// One day of the proposal for a year, set against what the calendar already holds. State: missing (not in the
    /// calendar), present (same date), different (the calendar holds another date for it: kept), taken (the date is
    /// already another holiday).
    /// </summary>
    public sealed record HolidayProposalRowDto(string GroupKey, int DayIndex, DateTime Date, string Label, string Kind,
        bool Estimated, string State, HolidayDto? Existing);

    public sealed record ExternalHolidayDto(DateTime Date, string Name, bool InCalendar);

    public sealed record HolidayProposalDto(int Year, IReadOnlyList<HolidayProposalRowDto> Days, bool ExternalEnabled,
        string? ExternalSource, string? ExternalError, IReadOnlyList<ExternalHolidayDto> External);

    public sealed record StageThresholdDto(string Stage, int WarningDays, int CriticalDays, bool IsDefault);

    public sealed record WorkCalendarDto(IReadOnlyList<HolidayDto> Holidays, IReadOnlyList<StageThresholdDto> Thresholds,
        int DefaultWarningDays, int DefaultCriticalDays);

    public sealed class SaveHolidayRequest
    {
        public DateTime Date { get; set; }
        public string Label { get; set; } = string.Empty;
    }

    public sealed class SaveThresholdRequest
    {
        public int WarningDays { get; set; }
        public int CriticalDays { get; set; }
    }

    /// <summary>The thresholds of every stage: the configured ones, the defaults for the others.</summary>
    public sealed class StageThresholds(IReadOnlyDictionary<string, (int Warning, int Critical)> configured)
    {
        public static readonly StageThresholds Defaults = new(new Dictionary<string, (int, int)>());

        public (int Warning, int Critical, bool IsDefault) For(string? stage) =>
            stage != null && configured.TryGetValue(stage, out var t)
                ? (t.Warning, t.Critical, false)
                : (WorkCalendarDefaults.WarningDays, WorkCalendarDefaults.CriticalDays, true);
    }

    public interface IWorkCalendarService
    {
        /// <summary>The working-day calendar (weekends and holidays), read once per request.</summary>
        Task<WorkingDays> GetWorkingDaysAsync();
        Task<StageThresholds> GetThresholdsAsync();
        Task<WorkCalendarDto> GetAsync();
        Task<HolidayDto> AddHolidayAsync(SaveHolidayRequest request);
        Task<IReadOnlyList<HolidayDto>?> ConfirmHolidayAsync(string id, ConfirmHolidayRequest request);
        Task<HolidayProposalDto> GetProposalAsync(int year, IReadOnlyList<ExternalHolidayDto>? external = null, string? externalError = null, string? externalSource = null, bool externalEnabled = false);
        Task<IReadOnlyList<HolidayDto>> ApplyProposalAsync(int year);
        Task<bool> DeleteHolidayAsync(string id);
        Task<StageThresholdDto> SaveThresholdAsync(string stage, SaveThresholdRequest request);
        Task<bool> ResetThresholdAsync(string stage);
    }

    /// <summary>
    /// The working-day calendar and the per-stage wait thresholds (business-alignment plan, phase 3), maintained by the
    /// functional administrator. Each change writes an audit row. The alert cache is dropped by any write (Program.cs).
    /// </summary>
    public class WorkCalendarService(AppDbContext context, IHttpContextAccessor httpContextAccessor, ILogger<WorkCalendarService> logger)
        : IWorkCalendarService
    {
        /// <summary>The workflow stages a threshold can be set for (the stages a dossier waits at, up to contractualisation).</summary>
        public static readonly string[] ThresholdStages =
        [
            "ELABORATION", "VALIDATION_SM", "VALIDATION_CE", "VALIDATION_ESTIMATION_SB", "READY_FOR_PUBLICATION",
            "TENDERING", "AWARDING", "CONTRACTING",
        ];

        public const int MaxThresholdDays = 365;

        private WorkingDays? _workingDays;
        private StageThresholds? _thresholds;

        public async Task<WorkingDays> GetWorkingDaysAsync() =>
            _workingDays ??= await LoadWorkingDaysAsync();

        private async Task<WorkingDays> LoadWorkingDaysAsync()
        {
            var days = await context.Holidays.AsNoTracking().Select(h => new { h.Date, h.Status }).ToListAsync();
            return new WorkingDays(days.Select(d => d.Date), days.Where(d => d.Status == HolidayStatuses.Provisional).Select(d => d.Date));
        }

        public async Task<StageThresholds> GetThresholdsAsync() =>
            _thresholds ??= new StageThresholds((await context.StageThresholds.AsNoTracking().ToListAsync())
                .ToDictionary(t => t.Stage, t => (t.WarningDays, t.CriticalDays)));

        public async Task<WorkCalendarDto> GetAsync()
        {
            var holidays = await context.Holidays.AsNoTracking().OrderBy(h => h.Date)
                .ToListAsync();
            var thresholds = await GetThresholdsAsync();
            return new WorkCalendarDto([.. holidays.Select(HolidayDto.From)],
                [.. ThresholdStages.Select(s => { var t = thresholds.For(s); return new StageThresholdDto(s, t.Warning, t.Critical, t.IsDefault); })],
                WorkCalendarDefaults.WarningDays, WorkCalendarDefaults.CriticalDays);
        }

        public async Task<HolidayDto> AddHolidayAsync(SaveHolidayRequest request)
        {
            var label = (request.Label ?? string.Empty).Trim();
            if (request.Date == default) throw new ArgumentException("La date du jour férié est obligatoire.");
            if (label.Length is 0 or > 120) throw new ArgumentException("Le libellé est obligatoire (120 caractères au plus).");
            var day = request.Date.Date;
            if (await context.Holidays.AnyAsync(h => h.Date == day))
                throw new ArgumentException($"Le {day:dd/MM/yyyy} est déjà un jour férié.");
            var holiday = new Holiday
            {
                Date = day, Label = label, UpdatedById = UserId(), Kind = HolidayKinds.Other, Status = HolidayStatuses.Confirmed,
                Source = "Ajouté à la main", ConfirmedAt = DateTime.UtcNow, ConfirmedById = UserId(),
            };
            context.Holidays.Add(holiday);
            Audit("WorkCalendar.HolidayAdd", holiday.Id, $"{day:yyyy-MM-dd} {label}", null);
            await context.SaveChangesAsync();
            _workingDays = null;
            return HolidayDto.From(holiday);
        }

        public async Task<IReadOnlyList<HolidayDto>?> ConfirmHolidayAsync(string id, ConfirmHolidayRequest request)
        {
            var source = (request.Source ?? string.Empty).Trim();
            if (request.Date == default) throw new ArgumentException("La date annoncée est obligatoire.");
            if (source.Length is < 3 or > 300)
                throw new ArgumentException("Indiquez la source de la date (ex. « Communiqué du ministère des Habous du 19/03/2026 »), 300 caractères au plus.");
            var holiday = await context.Holidays.FirstOrDefaultAsync(h => h.Id == id);
            if (holiday == null) return null;

            var group = holiday.GroupKey == null
                ? [holiday]
                : await context.Holidays.Where(h => h.GroupKey == holiday.GroupKey).OrderBy(h => h.DayIndex).ToListAsync();
            var shift = request.Date.Date - holiday.Date.Date;
            if (Math.Abs(shift.TotalDays) > 60) throw new ArgumentException("La nouvelle date est à plus de 60 jours de l’actuelle : supprimez ce jour et ajoutez-le de nouveau.");
            var groupIds = group.Select(h => h.Id).ToList();
            var targets = group.Select(h => h.Date.Date + shift).ToList();
            var taken = await context.Holidays.AsNoTracking()
                .Where(h => targets.Contains(h.Date) && !groupIds.Contains(h.Id)).Select(h => new { h.Date, h.Label }).FirstOrDefaultAsync();
            if (taken != null) throw new ArgumentException($"Le {taken.Date:dd/MM/yyyy} est déjà un jour férié ({taken.Label}).");

            var before = group.Select(h => new { h.DayIndex, Date = h.Date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), h.Status }).ToList();
            var now = DateTime.UtcNow;
            // the dates are unique: park the group on placeholder days first, so a one-day shift never collides with itself
            await using var transaction = shift == TimeSpan.Zero ? null : await context.Database.BeginTransactionAsync();
            if (shift != TimeSpan.Zero)
            {
                for (var i = 0; i < group.Count; i++) group[i].Date = new DateTime(1901, 1, 1).AddDays(i);
                await context.SaveChangesAsync();
            }
            for (var i = 0; i < group.Count; i++)
            {
                group[i].Date = targets[i];
                group[i].Status = HolidayStatuses.Confirmed;
                group[i].Source = source;
                group[i].ConfirmedAt = now;
                group[i].ConfirmedById = UserId();
                group[i].UpdatedAt = now;
                group[i].UpdatedById = UserId();
            }
            Audit("WorkCalendar.HolidayConfirm", holiday.GroupKey ?? holiday.Id, $"{holiday.Label} → {request.Date:yyyy-MM-dd}",
                new { before, after = group.Select(h => new { h.DayIndex, Date = h.Date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) }), source });
            await context.SaveChangesAsync();
            if (transaction != null) await transaction.CommitAsync();
            _workingDays = null;
            return [.. group.Select(HolidayDto.From)];
        }

        public async Task<HolidayProposalDto> GetProposalAsync(int year, IReadOnlyList<ExternalHolidayDto>? external = null,
            string? externalError = null, string? externalSource = null, bool externalEnabled = false)
        {
            var proposal = MoroccoHolidays.For(year);
            var existing = await context.Holidays.AsNoTracking()
                .Where(h => h.Date >= new DateTime(year - 1, 12, 1) && h.Date < new DateTime(year + 1, 2, 1)).ToListAsync();
            var byGroup = existing.Where(h => h.GroupKey != null).GroupBy(h => (h.GroupKey!, h.DayIndex)).ToDictionary(g => g.Key, g => g.First());
            var byDate = existing.ToDictionary(h => h.Date.Date);
            var rows = proposal.Select(p =>
            {
                if (byGroup.TryGetValue((p.GroupKey, p.DayIndex), out var mine))
                {
                    return new HolidayProposalRowDto(p.GroupKey, p.DayIndex, p.Date, p.Label, p.Kind, p.Estimated,
                        mine.Date.Date == p.Date ? "present" : "different", HolidayDto.From(mine));
                }
                if (byDate.TryGetValue(p.Date, out var other))
                {
                    return new HolidayProposalRowDto(p.GroupKey, p.DayIndex, p.Date, p.Label, p.Kind, p.Estimated,
                        other.GroupKey == null && other.Kind == HolidayKinds.Other ? "present" : "taken", HolidayDto.From(other));
                }
                return new HolidayProposalRowDto(p.GroupKey, p.DayIndex, p.Date, p.Label, p.Kind, p.Estimated, "missing", null);
            }).ToList();
            var calendarDays = existing.Select(h => h.Date.Date).ToHashSet();
            return new HolidayProposalDto(year, rows, externalEnabled, externalSource, externalError,
                [.. (external ?? []).Select(e => e with { InCalendar = calendarDays.Contains(e.Date.Date) })]);
        }

        public async Task<IReadOnlyList<HolidayDto>> ApplyProposalAsync(int year)
        {
            var proposal = await GetProposalAsync(year);
            var now = DateTime.UtcNow;
            var added = proposal.Days.Where(d => d.State == "missing").Select(d => new Holiday
            {
                Date = d.Date,
                Label = d.Label,
                Kind = d.Kind,
                GroupKey = d.GroupKey,
                DayIndex = d.DayIndex,
                Status = d.Estimated ? HolidayStatuses.Provisional : HolidayStatuses.Confirmed,
                Source = d.Estimated ? MoroccoHolidays.EstimateSource : MoroccoHolidays.LegalSource,
                EstimatedDate = d.Estimated ? d.Date : null,
                ConfirmedAt = d.Estimated ? null : now,
                ConfirmedById = d.Estimated ? null : UserId(),
                UpdatedById = UserId(),
            }).ToList();
            if (added.Count == 0) return [];
            context.Holidays.AddRange(added);
            Audit("WorkCalendar.HolidayGenerate", year.ToString(System.Globalization.CultureInfo.InvariantCulture), $"{added.Count} jours pour {year}",
                new { added = added.Select(h => new { Date = h.Date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), h.Label, h.Status }) });
            await context.SaveChangesAsync();
            _workingDays = null;
            return [.. added.Select(HolidayDto.From)];
        }

        public async Task<bool> DeleteHolidayAsync(string id)
        {
            var holiday = await context.Holidays.FirstOrDefaultAsync(h => h.Id == id);
            if (holiday == null) return false;
            context.Holidays.Remove(holiday);
            Audit("WorkCalendar.HolidayDelete", holiday.Id, $"{holiday.Date:yyyy-MM-dd} {holiday.Label}", null);
            await context.SaveChangesAsync();
            _workingDays = null;
            return true;
        }

        public async Task<StageThresholdDto> SaveThresholdAsync(string stage, SaveThresholdRequest request)
        {
            if (!ThresholdStages.Contains(stage)) throw new ArgumentException($"Étape inconnue : {stage}.");
            if (request.WarningDays < 1 || request.CriticalDays > MaxThresholdDays || request.CriticalDays <= request.WarningDays)
                throw new ArgumentException($"Les seuils doivent vérifier 1 ≤ attente longue < bloqué ≤ {MaxThresholdDays} jours ouvrés.");
            var row = await context.StageThresholds.FirstOrDefaultAsync(t => t.Stage == stage);
            var before = row == null ? null : new { row.WarningDays, row.CriticalDays };
            if (row == null)
            {
                row = new StageThreshold { Stage = stage };
                context.StageThresholds.Add(row);
            }
            row.WarningDays = request.WarningDays;
            row.CriticalDays = request.CriticalDays;
            row.UpdatedAt = DateTime.UtcNow;
            row.UpdatedById = UserId();
            Audit("WorkCalendar.ThresholdSave", stage, stage, new { before, after = new { request.WarningDays, request.CriticalDays } });
            await context.SaveChangesAsync();
            _thresholds = null;
            return new StageThresholdDto(stage, row.WarningDays, row.CriticalDays, false);
        }

        public async Task<bool> ResetThresholdAsync(string stage)
        {
            var row = await context.StageThresholds.FirstOrDefaultAsync(t => t.Stage == stage);
            if (row == null) return false;
            context.StageThresholds.Remove(row);
            Audit("WorkCalendar.ThresholdReset", stage, stage, new { before = new { row.WarningDays, row.CriticalDays } });
            await context.SaveChangesAsync();
            _thresholds = null;
            return true;
        }

        private string? UserId() => httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        private void Audit(string operation, string resourceId, string name, object? changes)
        {
            var http = httpContextAccessor.HttpContext;
            var user = http?.User;
            logger.LogInformation("Work calendar {Operation} on {ResourceId} by {UserId}", operation, resourceId, UserId() ?? "anonymous");
            context.AuditLogs.Add(new AuditLog
            {
                Timestamp = DateTime.UtcNow,
                UserId = UserId() ?? "anonymous",
                UserEmail = user?.FindFirst(ClaimTypes.Email)?.Value,
                UserRole = user?.FindFirst(ClaimTypes.Role)?.Value,
                Operation = operation,
                ResourceType = "WorkCalendar",
                ResourceId = resourceId,
                ResourceName = name,
                Result = AuditResults.Success,
                ClientIpAddress = http?.Connection.RemoteIpAddress?.ToString(),
                RequestId = http?.TraceIdentifier,
                Changes = changes == null ? null : JsonSerializer.Serialize(changes),
                Category = AuditCategories.System,
                Severity = AuditSeverity.Information,
            });
        }
    }
}
