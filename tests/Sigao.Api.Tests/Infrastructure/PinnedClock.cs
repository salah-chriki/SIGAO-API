using System.Diagnostics;
using System.Globalization;

namespace Sigao.Api.Tests.Infrastructure;

/// <summary>
/// The API's clock in tests: a fixed start instant that then advances with real elapsed time, so the order of
/// writes inside a run is kept (moves sort by RecordedAt) while every working-day date the API computes from today
/// (stage thresholds, the bid-opening date) is the same whatever day the suite runs. The start is
/// 2026-11-15 09:00 UTC (the day the snapshots were approved; mid-morning, so no time zone moves it to another
/// calendar day); SIGAO_TEST_NOW (an ISO 8601 instant) overrides it for a scratch run.
/// </summary>
public sealed class PinnedClock(DateTimeOffset start) : TimeProvider
{
    public static readonly DateTimeOffset DefaultStart = new(2026, 11, 15, 9, 0, 0, TimeSpan.Zero);

    private readonly Stopwatch _elapsed = Stopwatch.StartNew();

    public static DateTimeOffset Start() =>
        Environment.GetEnvironmentVariable("SIGAO_TEST_NOW") is { Length: > 0 } text
            ? DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal)
            : DefaultStart;

    public override DateTimeOffset GetUtcNow() => start.ToUniversalTime() + _elapsed.Elapsed;
}
