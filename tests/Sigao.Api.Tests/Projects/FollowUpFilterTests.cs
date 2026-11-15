using System.Net;
using System.Text.Json.Nodes;
using Sigao.Api.Tests.Infrastructure;
using sigao.api.DTOs;
using sigao.api.Models;
using sigao.api.Utilities;

namespace Sigao.Api.Tests.Projects;

/// <summary>
/// The /daos follow-up filters (phase, waitingFor, situation, launchYear, nature, passationMode, priority;
/// Utilities/DaoFollowUp) and the /users account status (Utilities/AccountStatus).
/// </summary>
[Collection(ApiCollection.Name)]
public class FollowUpFilterTests(ApiFixture fixture)
{
    // ---- rules

    private static DashboardMarketDto Market(bool holder, bool st, bool? approved = null, bool? budget = null, string stage = "CONTRACTING") => new()
    {
        Stage = stage,
        Contract = new DashboardContractDto { SignedByHolder = holder, SignedByST = st, MarketApproved = approved, BudgetApproved = budget },
    };

    [Theory]
    [InlineData("ELABORATION", "ST")]
    [InlineData("VALIDATION_SM", "SM")]
    [InlineData("VALIDATION_CE", "CE")]
    [InlineData("VALIDATION_ESTIMATION_SB", "SB")]
    [InlineData("READY_FOR_PUBLICATION", "SM")]
    [InlineData("TENDERING", "SM")]
    [InlineData("AWARDING", "SM")]
    [InlineData("EXECUTION", "")]
    [InlineData("CLOSED", "")]
    public void Roles_waited_on_before_contracting(string stage, string roles) =>
        Assert.Equal(roles, string.Join(",", DaoFollowUp.RolesWaitedOn(stage, null)));

    [Fact]
    public void Roles_waited_on_while_contracting_follow_the_markets()
    {
        string Roles(params DashboardMarketDto[] markets) => string.Join(",", DaoFollowUp.RolesWaitedOn("CONTRACTING", markets));
        Assert.Equal("", Roles()); // no market yet
        Assert.Equal("ST,SM", Roles(Market(holder: false, st: false))); // the SM records the holder's signature, the ST signs
        Assert.Equal("ST", Roles(Market(holder: true, st: false))); // only the ST's signature is missing
        Assert.Equal("SM", Roles(Market(holder: true, st: true))); // the SM approves
        Assert.Equal("SB", Roles(Market(holder: true, st: true, approved: true))); // the SB engages the budget
        Assert.Equal("SM", Roles(Market(holder: true, st: true, approved: true, budget: true))); // visa, notifications, OS
        Assert.Equal("", Roles(Market(holder: false, st: false, stage: "EXECUTION"))); // a market past contracting
        Assert.Equal("ST,SB", Roles(Market(holder: true, st: false), Market(holder: true, st: true, approved: true)));
    }

    [Fact]
    public void Stage_filter_takes_a_stage_or_a_phase()
    {
        Assert.True(DaoFollowUp.AcceptsStage(null, "TENDERING"));
        Assert.True(DaoFollowUp.AcceptsStage("all", "TENDERING"));
        Assert.True(DaoFollowUp.AcceptsStage(" TENDERING ", "TENDERING"));
        Assert.True(DaoFollowUp.AcceptsStage("PHASE_PREPARATION", "VALIDATION_ESTIMATION_SB"));
        // the tracker's phases (SIGAO-3 lib/lifecycle-phases.ts): « Prêt pour publication » is still preparation,
        // contractualisation is part of the passation
        Assert.True(DaoFollowUp.AcceptsStage("PHASE_PREPARATION", "READY_FOR_PUBLICATION"));
        Assert.False(DaoFollowUp.AcceptsStage("PHASE_PREPARATION", "TENDERING"));
        Assert.True(DaoFollowUp.AcceptsStage("PHASE_PASSATION", "AWARDING"));
        Assert.True(DaoFollowUp.AcceptsStage("PHASE_PASSATION", "CONTRACTING"));
        Assert.False(DaoFollowUp.AcceptsStage("PHASE_PASSATION", "READY_FOR_PUBLICATION"));
        Assert.Equal(
            ["ELABORATION", "VALIDATION_SM", "VALIDATION_CE", "VALIDATION_ESTIMATION_SB", "READY_FOR_PUBLICATION"],
            DaoFollowUp.PhaseStages[DaoFollowUp.PhasePreparation]);
        Assert.Equal(["TENDERING", "AWARDING", "CONTRACTING"], DaoFollowUp.PhaseStages[DaoFollowUp.PhasePassation]);
        Assert.False(DaoFollowUp.AcceptsStage("PHASE_UNKNOWN", "ELABORATION"));
    }

    [Fact]
    public void Late_launch_is_a_past_planned_date_on_an_AO_not_launched()
    {
        var today = new DateTime(2026, 11, 9, 15, 0, 0, DateTimeKind.Utc);
        Assert.True(DaoFollowUp.IsLaunchLate("ELABORATION", new DateTime(2026, 11, 8), today));
        Assert.True(DaoFollowUp.IsLaunchLate("READY_FOR_PUBLICATION", new DateTime(2026, 1, 1), today));
        Assert.False(DaoFollowUp.IsLaunchLate("ELABORATION", new DateTime(2026, 11, 9), today)); // due today: not late yet
        Assert.False(DaoFollowUp.IsLaunchLate("TENDERING", new DateTime(2026, 1, 1), today)); // launched
        Assert.False(DaoFollowUp.IsLaunchLate("ELABORATION", null, today));
        Assert.False(DaoFollowUp.IsLaunchLate("ELABORATION", default(DateTime), today)); // no date entered
    }

    [Fact]
    public void Account_status()
    {
        var now = new DateTime(2026, 11, 9, 12, 0, 0, DateTimeKind.Utc);
        var active = new User { IsActive = true, LastLoginAt = now.AddDays(-1) };
        var locked = new User { IsActive = true, LastLoginAt = now.AddDays(-1), LockedUntil = now.AddMinutes(10), ForcePasswordChange = true };
        var unlocked = new User { IsActive = true, LastLoginAt = now.AddDays(-1), LockedUntil = now.AddMinutes(-10) };
        var off = new User { IsActive = false, LockedUntil = now.AddMinutes(10) };
        var fresh = new User { IsActive = true, ForcePasswordChange = true };

        Assert.Equal(AccountStatus.Active, AccountStatus.Of(active, now));
        Assert.Equal(AccountStatus.Locked, AccountStatus.Of(locked, now));
        Assert.Equal(AccountStatus.Active, AccountStatus.Of(unlocked, now));
        Assert.Equal(AccountStatus.Inactive, AccountStatus.Of(off, now));
        Assert.Equal(AccountStatus.MustChangePassword, AccountStatus.Of(fresh, now));

        // the filter finds every state a user is in, not only the one shown
        Assert.True(AccountStatus.Is(locked, AccountStatus.MustChangePassword, now));
        Assert.True(AccountStatus.Is(fresh, AccountStatus.NeverSignedIn, now));
        Assert.True(AccountStatus.Is(fresh, AccountStatus.Active, now));
        Assert.False(AccountStatus.Is(locked, AccountStatus.Active, now));
        Assert.False(AccountStatus.Is(active, "bogus", now));
    }

    // ---- GET /api/projects/summary

    [Fact]
    public async Task Summary_follow_up_filters()
    {
        var st = fixture.Factory.ClientFor(Seed.St);
        var admin = fixture.Factory.ClientFor(Seed.Admin);
        var names = new Dictionary<string, string>();
        async Task<string> Make(string name, Action<JsonObject> change)
        {
            // direction B: other tests' projects there are not listed (only ours are compared)
            var id = await ProjectApi.Create(admin, $"FU {name}", direction: Seed.DirectionB, division: Seed.DivisionB);
            await ProjectApi.Patch(admin, id, change);
            names[id] = name;
            return id;
        }

        await Make("late draft", p =>
        {
            p["dao"]!["expectedLaunchDate"] = "2025-01-15";
            p["dao"]!["nature"] = "Services";
            p["dao"]!["passationMode"] = "BC";
            p["dao"]!["priority"] = "Élevée";
        });
        await Make("returned", p =>
        {
            p["dao"]!["expectedLaunchDate"] = "2030-06-01";
            p["dao"]!["revisions"]!.AsArray().Add(new JsonObject { ["userId"] = Seed.Sm, ["from"] = "SM", ["comment"] = "Compléter le CPS", ["date"] = "2026-04-15T10:00:00Z", ["treated"] = false });
        });
        await Make("with CE", p =>
        {
            p["dao"]!["stage"] = "VALIDATION_CE";
            p["dao"]!["expectedLaunchDate"] = "2030-06-01";
        });
        await Make("late publication", p =>
        {
            p["dao"]!["stage"] = "READY_FOR_PUBLICATION";
            p["dao"]!["expectedLaunchDate"] = "2025-03-01";
        });
        await Make("tendering", p =>
        {
            p["dao"]!["stage"] = "TENDERING";
            p["dao"]!["expectedLaunchDate"] = "2025-03-01";
        });
        await Make("contracting", p =>
        {
            p["dao"]!["stage"] = "CONTRACTING";
            var lots = p["dao"]!["lots"]!.AsArray();
            p["markets"] = new JsonArray(new JsonObject
            {
                ["id"] = "",
                ["reference"] = "M-FU1/2026",
                ["stage"] = "CONTRACTING",
                ["lots"] = new JsonArray(new JsonObject { ["id"] = lots[0]!["id"]!.DeepClone() }),
                // the holder has signed, the ST has not: only the ST is waited on
                ["contract"] = new JsonObject { ["content"] = "", ["signedByST"] = false, ["signedByHolder"] = true },
            });
        });

        async Task<string> Matching(string query)
        {
            var response = await admin.GetAsync($"/api/projects/summary?directionId={Seed.DirectionB}&pageSize=0&{query}");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var items = (await Json.Read(response))["items"]!.AsArray();
            return string.Join(" | ", items
                .Select(i => i!["id"]!.GetValue<string>())
                .Where(names.ContainsKey)
                .Select(id => names[id])
                .OrderBy(n => n, StringComparer.Ordinal));
        }

        Assert.Equal("late draft | late publication | returned | with CE", await Matching("stage=PHASE_PREPARATION"));
        Assert.Equal("contracting | tendering", await Matching("stage=PHASE_PASSATION"));
        Assert.Equal("contracting | late draft | returned", await Matching("waitingFor=ST"));
        Assert.Equal("late publication | tendering", await Matching("waitingFor=SM"));
        Assert.Equal("with CE", await Matching("waitingFor=CE"));
        Assert.Equal("", await Matching("waitingFor=SB"));
        Assert.Equal("late draft | late publication", await Matching("situation=late"));
        Assert.Equal("returned", await Matching("situation=correction"));
        Assert.Equal("", await Matching("situation=bogus"));
        Assert.Equal("returned | with CE", await Matching("launchYear=2030"));
        Assert.Equal("late draft", await Matching("nature=Services"));
        Assert.Equal("late draft", await Matching("passationMode=BC"));
        Assert.Equal("late draft", await Matching("priority=%C3%89lev%C3%A9e"));
        Assert.Equal("late draft", await Matching("waitingFor=ST&situation=late"));
        Assert.Equal("contracting | late draft | late publication | returned | tendering | with CE",
            await Matching("situation=all&waitingFor=all&stage=all&launchYear=all"));

        var facets = await Json.Read(await admin.GetAsync("/api/projects/summary/facets"));
        Assert.Contains("Services", facets["natures"]!.AsArray().Select(n => n!.GetValue<string>()));
        Assert.Contains("BC", facets["passationModes"]!.AsArray().Select(n => n!.GetValue<string>()));
        Assert.Contains(2030, facets["launchYears"]!.AsArray().Select(n => n!.GetValue<int>()));
    }

    // ---- GET /api/users/page

    [Fact]
    public async Task Users_page_status_filter()
    {
        async Task<JsonObject> Page(string query)
        {
            var response = await fixture.Factory.ClientFor(Seed.Admin).GetAsync($"/api/users/page?pageSize=100&{query}");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await Json.Read(response)).AsObject();
        }

        var all = await Page("");
        var total = all["total"]!.GetValue<int>();
        Assert.True(total > 3);
        // every row says its account state
        Assert.All(all["items"]!.AsArray(), u => Assert.False(string.IsNullOrEmpty(u!["accountStatus"]?.GetValue<string>())));

        // other tests may lock or deactivate users of the shared database: compare with the states the rows report
        var states = all["items"]!.AsArray().Select(u => u!["accountStatus"]!.GetValue<string>()).ToList();
        Assert.Equal(states.Count(s => s is not ("inactive" or "locked")), (await Page("status=active"))["total"]!.GetValue<int>());
        Assert.Equal(states.Count(s => s == "inactive"), (await Page("status=inactive"))["total"]!.GetValue<int>());
        Assert.True((await Page("status=locked"))["total"]!.GetValue<int>() >= states.Count(s => s == "locked"));
        Assert.Equal(total, (await Page("status=all"))["total"]!.GetValue<int>());
        Assert.Equal(0, (await Page("status=bogus"))["total"]!.GetValue<int>());
        Assert.Equal(
            all["items"]!.AsArray().Count(u => u!["lastLoginAt"] is null),
            (await Page("status=never"))["total"]!.GetValue<int>());
    }
}
