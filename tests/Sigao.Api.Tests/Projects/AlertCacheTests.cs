using System.Net;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using Sigao.Api.Tests.Infrastructure;
using sigao.api.DTOs;
using sigao.api.Services;

namespace Sigao.Api.Tests.Projects;

/// <summary>
/// The alert centre's short cache (Services/AlertCache, perf/round-4): a repeated read is served from it, any write
/// to the API drops it, and one dossier's alerts are never cached.
/// </summary>
[Collection(ApiCollection.Name)]
public class AlertCacheTests(ApiFixture fixture)
{
    private ApiFactory Api => fixture.Factory;

    private async Task<JsonObject> Alerts(string user, string? projectId = null)
    {
        var response = await Api.ClientFor(user).GetAsync(projectId == null ? "/api/alerts" : $"/api/alerts?projectId={projectId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await Json.Read(response)).AsObject();
    }

    private static string GeneratedAt(JsonObject response) => response["generatedAt"]!.GetValue<string>();

    [Fact]
    public async Task A_repeated_read_is_served_from_the_cache_until_a_write()
    {
        var id = await ProjectApi.Create(Api.ClientFor(Seed.Admin), $"Cache {Guid.NewGuid():N}",
            initiator: Seed.OtherSt, direction: Seed.DirectionB, division: Seed.DivisionB);

        var first = await Alerts(Seed.Admin);
        var again = await Alerts(Seed.Admin);
        Assert.Equal(GeneratedAt(first), GeneratedAt(again));

        // a write (here: the dossier goes to the SM, whom nobody can play in direction B) is seen at once
        await ProjectApi.Patch(Api.ClientFor(Seed.Admin), id, p => p["dao"]!["stage"] = "VALIDATION_SM");
        var after = await Alerts(Seed.Admin);
        Assert.NotEqual(GeneratedAt(first), GeneratedAt(after));
        Assert.Contains(after["alerts"]!.AsArray(), a =>
            a!["projectId"]!.GetValue<string>() == id && a["type"]!.GetValue<string>() == "NO_ACTOR");
    }

    [Fact]
    public async Task One_dossiers_alerts_are_always_computed()
    {
        var id = await ProjectApi.Create(Api.ClientFor(Seed.St), $"Cache one {Guid.NewGuid():N}");
        var first = await Alerts(Seed.St, id);
        await Task.Delay(20);
        Assert.NotEqual(GeneratedAt(first), GeneratedAt(await Alerts(Seed.St, id)));
    }

    [Fact]
    public async Task Entries_expire_and_concurrent_reads_share_one_computation()
    {
        var clock = new ManualClock();
        var cache = new AlertCache(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Alerts:CacheSeconds"] = "30" }).Build(), clock);
        var computed = 0;
        var gate = new TaskCompletionSource();
        async Task<AlertsResponse> Compute()
        {
            Interlocked.Increment(ref computed);
            await gate.Task;
            return new AlertsResponse { GeneratedAt = clock.GetUtcNow().UtcDateTime };
        }

        var a = cache.GetOrComputeAsync("Admin|*", Compute);
        var b = cache.GetOrComputeAsync("Admin|*", Compute);
        gate.SetResult();
        Assert.Same(await a, await b);
        Assert.Equal(1, computed);

        clock.Advance(TimeSpan.FromSeconds(29));
        await cache.GetOrComputeAsync("Admin|*", Compute);
        Assert.Equal(1, computed);

        clock.Advance(TimeSpan.FromSeconds(2));
        await cache.GetOrComputeAsync("Admin|*", Compute);
        Assert.Equal(2, computed);

        cache.Invalidate();
        await cache.GetOrComputeAsync("Admin|*", Compute);
        Assert.Equal(3, computed);

        // a failure is not kept
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            cache.GetOrComputeAsync("SM|u1", () => throw new InvalidOperationException()));
        await cache.GetOrComputeAsync("SM|u1", Compute);
        Assert.Equal(4, computed);
    }

    private sealed class ManualClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 11, 13, 9, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan by) => _now += by;
    }
}
