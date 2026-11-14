using System.Text.Json.Nodes;
using Sigao.Api.Tests.Infrastructure;

namespace Sigao.Api.Tests.Projects;

/// <summary>
/// Characterization of the project write path (cleanup hotspots #4 and #5): PATCH /api/projects/{id} with a whole
/// ProjectDto, which ProjectService.UpdateAsync, ProjectPropertiesService (lots, revisions, markets) and BidManager
/// diff into the entity graph. The test walks a DAO through the workflow the way the frontend views do (take the
/// project, change what the handler changes, send it with only the new history entry) and records, per step, the
/// PATCH status and what changed in GET /full.
/// Snapshots (*.verified.json) are the current behavior; never re-accept them to make a refactoring pass.
/// </summary>
[Collection(ApiCollection.Name)]
public class ProjectWorkflowTests(ApiFixture fixture)
{
    private sealed class Walk(ApiFixture fixture, string id)
    {
        public readonly Snapshot Snap = new();
        public readonly JsonObject Steps = new();
        private JsonObject? _before;
        public string Id => id;

        public async Task<JsonObject> Current() => await ProjectApi.Full(fixture.Factory.ClientFor(Seed.Admin), id);

        public async Task Start() => _before = Flat(Snap.Normalize(Snapshot.Canonicalize(await Current()))!);

        /// <summary>Apply a handler's change as `user` and record the outcome</summary>
        public async Task Step(string name, string user, Action<JsonObject> change, JsonArray? history = null, string? targetId = null)
        {
            var body = await Current();
            change(body);
            body["history"] = history ?? new JsonArray();
            var response = await fixture.Factory.ClientFor(user).PatchAsync($"/api/projects/{targetId ?? id}", Json.Body(body));
            var shot = await Snap.Of(response);
            var after = Flat(Snap.Normalize(Snapshot.Canonicalize(await Current()))!);
            var changed = new JsonObject();
            foreach (var key in _before!.Select(kv => kv.Key).Union(after.Select(kv => kv.Key)).OrderBy(k => k, StringComparer.Ordinal))
            {
                var was = _before![key]?.ToJsonString(); var now = after[key]?.ToJsonString();
                if (was != now)
                    changed[key] = new JsonArray(_before.ContainsKey(key) ? _before[key]?.DeepClone() : "<absent>", after.ContainsKey(key) ? after[key]?.DeepClone() : "<absent>");
            }
            Steps[name] = new JsonObject { ["patch"] = shot["status"]!.DeepClone(), ["response"] = shot["body"]?.DeepClone(), ["changed"] = changed };
            _before = after;
        }

        private static JsonObject Flat(JsonNode node)
        {
            var flat = new JsonObject();
            void walk(JsonNode? n, string path)
            {
                switch (n)
                {
                    case JsonObject o when o.Count > 0: foreach (var kv in o) walk(kv.Value, path == "" ? kv.Key : $"{path}.{kv.Key}"); break;
                    // elements with an id are keyed by it, so a new history entry (newest first) doesn't shift the others
                    case JsonArray a when a.Count > 0:
                        for (var i = 0; i < a.Count; i++)
                            walk(a[i], a[i] is JsonObject e && e["id"] is JsonValue v && v.ToString() != "" ? $"{path}[{v}]" : $"{path}[{i}]");
                        break;
                    default: flat[path] = n?.DeepClone(); break;
                }
            }
            walk(node, "");
            return flat;
        }
    }

    private static JsonObject Dao(JsonObject p) => p["dao"]!.AsObject();
    private static JsonArray Lots(JsonObject p) => Dao(p)["lots"]!.AsArray();
    private static JsonObject Lot(JsonObject p, string number) => Lots(p).Single(l => l!["lotNumber"]!.GetValue<string>() == number)!.AsObject();
    private static JsonObject Market(JsonObject p, string reference) => p["markets"]!.AsArray().Single(m => m!["reference"]!.GetValue<string>() == reference)!.AsObject();

    private static JsonObject Bid(string company, string taxId, decimal amount) => new()
    {
        ["id"] = "",
        ["lotId"] = "",
        ["companyName"] = company,
        ["taxId"] = taxId,
        ["amount"] = amount,
        ["executionTimeframe"] = "3 Mois",
        ["submissionDate"] = "2026-03-01T00:00:00",
        ["observations"] = "",
    };

    [Fact]
    public async Task A_DAO_from_draft_to_execution()
    {
        var st = fixture.Factory.ClientFor(Seed.St);
        var walk = new Walk(fixture, await ProjectApi.Create(st, "Parcours complet"));
        await walk.Start();

        await walk.Step("ST submits to SM", Seed.St, p => Dao(p)["stage"] = "VALIDATION_SM",
            ProjectApi.History("DAO_SUBMITTED_SM", "VALIDATION_SM", Seed.St));
        await walk.Step("SM returns to ST with a revision", Seed.Sm, p =>
        {
            Dao(p)["stage"] = "ELABORATION";
            Dao(p)["revisions"]!.AsArray().Add(new JsonObject { ["userId"] = Seed.Sm, ["from"] = "SM", ["comment"] = "Compléter le CPS", ["date"] = "2026-04-15T10:00:00Z", ["treated"] = false });
        }, ProjectApi.History("DAO_RETURNED_TO_ST", "ELABORATION", Seed.Sm, details: "Compléter le CPS"));
        await walk.Step("ST edits the draft: title, lot 1 renamed, lot 2 budget, lot 3 added", Seed.St, p =>
        {
            Dao(p)["title"] = "Parcours complet (v2)";
            Lot(p, "1")["title"] = "Chambres froides A+";
            Lot(p, "2")["estimatedBudget"] = 120000;
            Lots(p).Add(new JsonObject { ["id"] = "", ["daoId"] = "", ["lotNumber"] = "3", ["title"] = "Quai", ["description"] = "Quai de chargement", ["estimatedBudget"] = 50000, ["bids"] = new JsonArray() });
        }, ProjectApi.History("DAO_DRAFT_SAVED", "ELABORATION", Seed.St));
        await walk.Step("ST removes lot 3", Seed.St, p => Lots(p).Remove(Lot(p, "3")),
            ProjectApi.History("DAO_DRAFT_SAVED", "ELABORATION", Seed.St));
        await walk.Step("ST resubmits, the SM revision marked treated", Seed.St, p =>
        {
            Dao(p)["stage"] = "VALIDATION_SM";
            Dao(p)["revisions"]![0]!["treated"] = true;
        }, ProjectApi.History("DAO_SUBMITTED_SM", "VALIDATION_SM", Seed.St));
        await walk.Step("SM sends to CE with a reference", Seed.Sm, p => { Dao(p)["stage"] = "VALIDATION_CE"; Dao(p)["reference"] = "07/2026"; },
            ProjectApi.History("DAO_SENT_TO_CE Référence: 07/2026", "VALIDATION_CE", Seed.Sm));
        await walk.Step("CE validates", Seed.Ce, p => Dao(p)["stage"] = "VALIDATION_ESTIMATION_SB",
            ProjectApi.History("DAO_VALIDATED_CE", "VALIDATION_ESTIMATION_SB", Seed.Ce));
        await walk.Step("SB validates the estimation", Seed.Sb, p => Dao(p)["stage"] = "READY_FOR_PUBLICATION",
            ProjectApi.History("ESTIMATION_VALIDATED_SB", "READY_FOR_PUBLICATION", Seed.Sb));
        await walk.Step("SM signs the DAO", Seed.Sm, p => Dao(p)["daoSigned"] = true,
            ProjectApi.History("DAO_SIGNED_SM", "READY_FOR_PUBLICATION", Seed.Sm));
        await walk.Step("SM publishes", Seed.Sm, p => Dao(p)["isPublished"] = true,
            ProjectApi.History("TENDER_PUBLISHED", "TENDERING", Seed.Sm));
        await walk.Step("SM transmits to the commission", Seed.Sm, p => { Dao(p)["commissionTransmission"] = true; Dao(p)["stage"] = "TENDERING"; },
            ProjectApi.History("DAO_TRANSMITTED_COMMISSION", "READY_FOR_PUBLICATION", Seed.Sm));
        await walk.Step("SM ends bidding", Seed.Sm, p => Dao(p)["stage"] = "AWARDING",
            ProjectApi.History("BIDDING_CLOSED_OPENING_PLIS", "AWARDING", Seed.Sm));
        await walk.Step("SM records bids on both lots", Seed.Sm, p =>
        {
            Lot(p, "1")["bids"]!.AsArray().Add(Bid("Alpha", "001234567000089", 180000));
            Lot(p, "1")["bids"]!.AsArray().Add(Bid("Beta", "001234567000090", 185000));
            Lot(p, "2")["bids"]!.AsArray().Add(Bid("Gamma", "001234567000091", 95000));
        }, ProjectApi.History("Le marché du lot 1 a été attribué à Alpha.", "AWARDING", Seed.Sm));
        await walk.Step("SM awards each lot and moves to contracting with one market per lot (one AUTO_GENERATE reference)", Seed.Sm, p =>
        {
            var markets = new JsonArray();
            foreach (var (number, company, reference) in new[] { ("1", "Alpha", "M-001/2026"), ("2", "Gamma", "AUTO_GENERATE") })
            {
                var lot = Lot(p, number);
                lot["awardedBidId"] = lot["bids"]!.AsArray().Single(b => b!["companyName"]!.GetValue<string>() == company)!["id"]!.DeepClone();
                markets.Add(new JsonObject
                {
                    ["id"] = "",
                    ["reference"] = reference,
                    ["stage"] = "CONTRACTING",
                    ["lots"] = new JsonArray(new JsonObject { ["id"] = lot["id"]!.DeepClone() }),
                    ["contract"] = new JsonObject { ["content"] = "", ["signedByST"] = false },
                });
            }
            p["markets"] = markets;
            p["stage"] = "CONTRACTING";
            Dao(p)["stage"] = "CONTRACTING";
        }, ProjectApi.History("AWARD_CONFIRMED", "CONTRACTING", Seed.Sm));

        foreach (var (who, field, value) in new (string, string, JsonNode)[]
        {
            (Seed.Sm, "signedByHolder", true), (Seed.St, "signedByST", true), (Seed.Sb, "budgetApproved", true),
            (Seed.Sm, "marketApproved", true), (Seed.Sm, "marketVisa", true), (Seed.Sm, "approvalNotified", true),
            (Seed.Sm, "prestataireSigned", true), (Seed.Sm, "finalGuaranteeUrl", "#"),
        })
            await walk.Step($"market M-001/2026: {field}", who, p => Market(p, "M-001/2026")["contract"]![field] = value.DeepClone(),
                ProjectApi.History($"CONTRACT_{field}", "CONTRACTING", who));

        await walk.Step("SM starts execution of M-001/2026", Seed.Sm, p =>
        {
            var m = Market(p, "M-001/2026");
            m["stage"] = "EXECUTION";
            m["contract"]!["serviceOrderUrl"] = "#";
            m["contract"]!["osNotificationDate"] = "2026-04-20";
            m["contract"]!["osEffectiveDate"] = "2026-04-21";
            m["execution"] = new JsonObject { ["status"] = "En cours" }; // sent by the view, not part of MarketDto
        }, ProjectApi.History("SERVICE_ORDER_ISSUED", "EXECUTION", Seed.Sm));

        await Verify(walk.Steps.ToJsonString(Json.Web), "json");
    }

    [Fact]
    public async Task PATCH_edge_cases()
    {
        var st = fixture.Factory.ClientFor(Seed.St);
        var walk = new Walk(fixture, await ProjectApi.Create(st, "Cas limites"));
        await walk.Start();
        var other = await ProjectApi.Create(st, "Autre projet");
        walk.Snap.Id(other);

        await walk.Step("a PATCH with no change and no history", Seed.St, _ => { });
        await walk.Step("history entries are appended, not replaced", Seed.St, _ => { },
            ProjectApi.History("NOTE_1", "ELABORATION", Seed.St, details: "première note"));
        await walk.Step("a body carrying another project's id, sent to this id", Seed.St, p => p["id"] = other);
        await walk.Step("project-level stage only (dao.stage untouched)", Seed.St, p => p["stage"] = "VALIDATION_SM");
        await walk.Step("a lot without lotNumber change but with a new id string", Seed.St, p => Lot(p, "1")["id"] = "not-a-real-lot");
        await walk.Step("an ST of direction B patches a direction A project", Seed.OtherSt, p => Dao(p)["title"] = "Modifié hors périmètre");
        await walk.Step("a user with no access rows patches it", Seed.NoAccess, p => Dao(p)["description"] = "Modifié sans accès");
        await walk.Step("PATCH an unknown id", Seed.St, _ => { }, targetId: "does-not-exist");
        await walk.Step("a negative lot budget", Seed.St, p => Lot(p, "2")["estimatedBudget"] = -5);
        await walk.Step("dao set to null", Seed.St, p => p["dao"] = null);

        var anonymous = await walk.Snap.Of(await fixture.Factory.CreateClient().PatchAsync($"/api/projects/{walk.Id}", Json.Body(new JsonObject())));
        walk.Steps["anonymous PATCH"] = anonymous;
        await Verify(walk.Steps.ToJsonString(Json.Web), "json");
    }

    [Fact]
    public async Task Creation_edge_cases_and_deletes()
    {
        var snap = new Snapshot();
        var st = fixture.Factory.ClientFor(Seed.St);
        object withDao(Action<Dictionary<string, object?>> change)
        {
            var dao = new Dictionary<string, object?>
            {
                ["title"] = "Création",
                ["description"] = "",
                ["stage"] = "ELABORATION",
                ["expectedLaunchDate"] = "2026-04-01",
                ["priority"] = "Moyenne",
                ["nature"] = "Travaux",
                ["passationMode"] = "AO",
                ["lots"] = new[] { new { lotNumber = "1", title = "Lot", description = "", estimatedBudget = 10 } },
            };
            change(dao);
            return new { projectMasterId = Seed.ProjectMaster, initiatorId = Seed.St, divisionId = Seed.DivisionA, directionId = Seed.DirectionA, dao };
        }

        var result = new JsonObject();
        foreach (var (name, body) in new (string, object)[]
        {
            ("without dao.stage", withDao(d => d.Remove("stage"))),
            ("without a title", withDao(d => d["title"] = "")),
            ("without lots", withDao(d => d["lots"] = Array.Empty<object>())),
            ("with a reference and an explicit budget", withDao(d => { d["reference"] = "09/2026"; d["estimatedBudget"] = 999; })),
            ("an unknown project master", new { projectMasterId = "nope", initiatorId = Seed.St, divisionId = Seed.DivisionA, directionId = Seed.DirectionA, dao = new { title = "x", stage = "ELABORATION", lots = new[] { new { lotNumber = "1", title = "Lot", description = "", estimatedBudget = 10 } } } }),
            ("an empty body", new { }),
        })
            result[$"POST {name}"] = await snap.Of(await st.PostAsync("/api/projects", Json.Body(body)));

        var id = await ProjectApi.Create(st, "À supprimer");
        snap.Id(id);
        result["DELETE /{id}/history?stage=ELABORATION (dev-only)"] = await snap.Of(await st.DeleteAsync($"/api/projects/{id}/history?stage=ELABORATION"));
        result["DELETE by an ST of direction B"] = await snap.Of(await fixture.Factory.ClientFor(Seed.OtherSt).DeleteAsync($"/api/projects/{id}"));
        result["GET after that DELETE"] = await snap.Of(await st.GetAsync($"/api/projects/{id}/full"));
        result["DELETE by its own ST"] = await snap.Of(await st.DeleteAsync($"/api/projects/{id}"));
        result["DELETE by Admin"] = await snap.Of(await fixture.Factory.ClientFor(Seed.Admin).DeleteAsync($"/api/projects/{id}"));
        result["GET after those DELETEs"] = await snap.Of(await st.GetAsync($"/api/projects/{id}/full"));
        var bare = await ProjectApi.Create(st, "Sans historique ajouté");
        snap.Id(bare);
        result["DELETE a fresh project by Admin"] = await snap.Of(await fixture.Factory.ClientFor(Seed.Admin).DeleteAsync($"/api/projects/{bare}"));
        result["DELETE unknown id"] = await snap.Of(await st.DeleteAsync("/api/projects/does-not-exist"));
        await Verify(result.ToJsonString(Json.Web), "json");
    }
}
