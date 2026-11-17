using Microsoft.Extensions.Configuration;
using sigao.api.DTOs;
using sigao.api.Services;

namespace Sigao.Api.Tests.Projects;

/// <summary>Services/FollowUpCache.cs: kept until a write, the day changes or the entry expires; keyed on its inputs.</summary>
public class FollowUpCacheTests
{
    private static (FollowUpCache Cache, AlertCache Writes, ManualClock Clock) Create(string seconds = "300")
    {
        var clock = new ManualClock();
        var config = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["FollowUp:CacheSeconds"] = seconds }).Build();
        var writes = new AlertCache(config, clock);
        return (new FollowUpCache(config, writes, clock), writes, clock);
    }

    private static HoldSubject Subject(string stage = "EXAMEN_SM", params DashboardMarketDto[] markets) =>
        new("p1", stage, 1000m, false, markets);

    [Fact]
    public void A_write_drops_every_entry()
    {
        var (cache, writes, _) = Create();
        var key = FollowUpCache.Key(Subject(), new DateTime(2026, 11, 17));
        var dto = new FollowUpDto();
        cache.Set(key, cache.Generation, dto);
        Assert.True(cache.TryGet(key, cache.Generation, out var hit));
        Assert.Same(dto, hit);

        writes.Invalidate();
        Assert.False(cache.TryGet(key, cache.Generation, out _));
    }

    [Fact]
    public void A_result_computed_while_a_write_ran_is_not_kept()
    {
        var (cache, writes, _) = Create();
        var key = FollowUpCache.Key(Subject(), new DateTime(2026, 11, 17));
        var before = cache.Generation;
        writes.Invalidate();
        cache.Set(key, before, new FollowUpDto());
        Assert.False(cache.TryGet(key, cache.Generation, out _));
    }

    [Fact]
    public void Entries_expire_and_zero_seconds_turns_the_cache_off()
    {
        var (cache, _, clock) = Create("60");
        var key = FollowUpCache.Key(Subject(), new DateTime(2026, 11, 17));
        cache.Set(key, cache.Generation, null); // "no follow-up" is kept too
        Assert.True(cache.TryGet(key, cache.Generation, out var none));
        Assert.Null(none);
        clock.Advance(TimeSpan.FromSeconds(61));
        Assert.False(cache.TryGet(key, cache.Generation, out _));

        var (off, _, _) = Create("0");
        off.Set(key, off.Generation, new FollowUpDto());
        Assert.False(off.Enabled);
        Assert.False(off.TryGet(key, off.Generation, out _));
    }

    [Fact]
    public void The_key_holds_the_day_and_every_input()
    {
        var day = new DateTime(2026, 11, 17);
        var key = FollowUpCache.Key(Subject(), day);
        Assert.NotEqual(key, FollowUpCache.Key(Subject(), day.AddDays(1)));
        Assert.NotEqual(key, FollowUpCache.Key(Subject("VALIDATION_CE"), day));
        Assert.NotEqual(key, FollowUpCache.Key(Subject(markets: new DashboardMarketDto { Id = "m1", Stage = "CONTRACTING" }), day));
        Assert.Equal(key, FollowUpCache.Key(Subject(), day));
    }

    private sealed class ManualClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 11, 17, 9, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan by) => _now += by;
    }
}
