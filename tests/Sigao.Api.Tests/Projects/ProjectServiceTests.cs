using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using Sigao.Api.Tests.Infrastructure;

namespace Sigao.Api.Tests.Projects;

/// <summary>
/// Characterization of the read models and the multipart create in ProjectService (cleanup hotspot #4), found
/// uncovered by the first mutation run: summary filtering and paging, pending actions, the process overview and
/// POST /api/projects/with-documents. Each test reports compact facts (names, totals, statuses) so a diff in the
/// snapshot reads as a behavior change. Snapshots (*.verified.json) are never re-accepted to make a refactoring pass.
/// </summary>
[Collection(ApiCollection.Name)]
public class ProjectServiceTests(ApiFixture fixture)
{
    // The follow-up holds dates counted from today (warningAt, criticalAt): InboxFollowUpTests checks it against the
    // dossier page's, the snapshot keeps the task rules' inputs
    private static JsonNode WithoutFollowUp(JsonNode row)
    {
        var copy = row.DeepClone();
        copy.AsObject().Remove("followUp");
        return copy;
    }

    private async Task<string> InDirectionC(string name, string initiator = Seed.St, string master = Seed.ProjectMaster, Action<JsonObject>? change = null,
        string direction = Seed.DirectionC, string division = Seed.DivisionC)
    {
        // filed by an Admin for the initiator: the direction and master do not match, which only an Admin may do (A14-09)
        var id = await ProjectApi.Create(fixture.Factory.ClientFor(Seed.Admin), name, initiator, direction, division, master);
        if (change != null) await ProjectApi.Patch(fixture.Factory.ClientFor(Seed.Admin), id, change);
        return id;
    }

    [Fact]
    public async Task Summary_filters_and_paging()
    {
        // the database is new for every run, so plain names are enough; direction C belongs to this test alone
        var alpha = await InDirectionC("Alpha froid", master: Seed.ProjectMaster2, change: p => p["dao"]!["reference"] = "01/2026");
        var beta = await InDirectionC("Beta eau", change: p => p["dao"]!["stage"] = "TENDERING");
        var gamma = await InDirectionC("Gamma électricité", initiator: Seed.Sm, master: Seed.ProjectMaster2);
        var mine = new[] { alpha, beta, gamma };
        var names = new Dictionary<string, string> { [alpha] = "Alpha", [beta] = "Beta", [gamma] = "Gamma" };

        var admin = fixture.Factory.ClientFor(Seed.Admin);
        var result = new JsonObject();
        foreach (var query in new[]
        {
            "", "search=alpha", "search=ALPHA", "search=%20%20alpha%20%20", "search=01/2026", "search=sm%20user", "search=%C3%A9lectricit%C3%A9", "search=ELECTRICITE", "search=froid%20alpha", "search=alpha%20eau", "search=programme%20eau", "search=nothing-matches",
            "stage=TENDERING", "stage=ELABORATION", "stage=all", "stage=",
            "projectMaster=pm-2", "projectMaster=pm-1", "projectMaster=none", "projectMaster=all",
            "directionId=dir-a", "directionId=all", "divisionId=div-a", "divisionId=div-c", "divisionId=all", "stage=%20TENDERING%20",
            "search=alpha&stage=ELABORATION&projectMaster=pm-2",
            "pageSize=2", "pageSize=2&page=2", "pageSize=2&page=3", "pageSize=2&page=0", "pageSize=2&page=-4", "pageSize=1&page=2", "pageSize=0", "pageSize=-1", "page=2",
        })
        {
            // queries bound to direction C see only this test's projects; a query with its own directionId sees other
            // tests' projects too, so there only ours are listed and the total (which counts theirs) is left out
            var bound = !query.Contains("directionId");
            var response = await admin.GetAsync(bound ? $"/api/projects/summary?directionId=dir-c&{query}" : $"/api/projects/summary?{query}");
            var body = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
            var items = body is JsonObject o && o["items"] is JsonArray a ? a : body as JsonArray ?? new JsonArray();
            result[query == "" ? "(directionId=dir-c only)" : query] = new JsonObject
            {
                ["status"] = (int)response.StatusCode,
                ["shape"] = body is JsonObject ? "page {items,total}" : "array",
                ["total"] = bound ? (body as JsonObject)?["total"]?.DeepClone() : "<counts other tests' projects>",
                ["items"] = new JsonArray(items
                    .Where(i => bound || names.ContainsKey(i!["id"]!.GetValue<string>()))
                    .Select(i => (JsonNode?)JsonValue.Create(names.GetValueOrDefault(i!["id"]!.GetValue<string>(), "(other)"))).ToArray()),
            };
        }

        // The page also reports per-project fields: pin the full row for each of our three projects
        var rows = await Json.Read(await admin.GetAsync("/api/projects/summary?directionId=dir-c"));
        var all = (rows is JsonObject ro ? ro["items"]!.AsArray() : rows.AsArray()).Where(r => mine.Contains(r!["id"]!.GetValue<string>())).ToList();
        var snap = new Snapshot();
        foreach (var m in mine) snap.Id(m);
        result["rows"] = new JsonArray(all.OrderBy(r => names[r!["id"]!.GetValue<string>()]).Select(r => snap.Normalize(Snapshot.Canonicalize(r))).ToArray());

        var facets = await Json.Read(await admin.GetAsync("/api/projects/summary/facets"));
        result["facets include dir-c, TENDERING, pm-2"] = new JsonArray(
            facets["directionIds"]!.AsArray().Any(d => d!.GetValue<string>() == Seed.DirectionC),
            facets["stages"]!.AsArray().Any(d => d!.GetValue<string>() == "TENDERING"),
            facets["projectMasterIds"]!.AsArray().Any(d => d!.GetValue<string>() == Seed.ProjectMaster2));
        await Verify(result.ToJsonString(Json.Web), "json");
    }

    [Fact]
    public async Task Pending_actions_per_viewer()
    {
        var admin = fixture.Factory.ClientFor(Seed.Admin);
        var byStage = new Dictionary<string, string>();
        foreach (var stage in new[] { "ELABORATION", "EXAMEN_SM", "VALIDATION_CE", "VALIDATION_ESTIMATION_SB", "TENDERING", "CONTRACTING", "RECEPTION", "LIQUIDATION", "CLOSED" })
            byStage[stage] = await InDirectionC($"Pending {stage}", change: p => p["dao"]!["stage"] = stage, direction: Seed.DirectionB, division: Seed.DivisionB);
        var forStage = byStage.ToDictionary(kv => kv.Value, kv => kv.Key);

        // one contracting project with real markets, signed by the ST on the first only
        var contracting = byStage["CONTRACTING"];
        await ProjectApi.Patch(admin, contracting, p =>
        {
            var lots = p["dao"]!["lots"]!.AsArray();
            var markets = new JsonArray();
            for (var i = 0; i < lots.Count; i++)
                markets.Add(new JsonObject
                {
                    ["id"] = "",
                    // distinct from the walk's M-001/2026: market references are unique across the shared test database (audit R17)
                    ["reference"] = $"M-PA{i + 1}/2026",
                    ["stage"] = "CONTRACTING",
                    ["lots"] = new JsonArray(new JsonObject { ["id"] = lots[i]!["id"]!.DeepClone() }),
                    ["contract"] = new JsonObject { ["content"] = "", ["signedByST"] = i == 0, ["budgetApproved"] = i == 0 ? true : null },
                });
            p["markets"] = markets;
        });

        var snap = new Snapshot();
        foreach (var id in byStage.Values) snap.Id(id);
        var result = new JsonObject();
        foreach (var (who, user) in new[] { ("Admin", Seed.Admin), ("ST in A (projects are in B)", Seed.St), ("ST in B", Seed.OtherSt), ("no access rows", Seed.NoAccess) })
        {
            var response = await fixture.Factory.ClientFor(user).GetAsync("/api/projects/pending-action-projects");
            var rows = JsonNode.Parse(await response.Content.ReadAsStringAsync())!.AsArray()
                .Where(r => forStage.ContainsKey(r!["id"]!.GetValue<string>())).ToList();
            result[who] = new JsonObject
            {
                ["status"] = (int)response.StatusCode,
                ["rows"] = new JsonArray(rows.OrderBy(r => forStage[r!["id"]!.GetValue<string>()], StringComparer.Ordinal)
                    .Select(r => snap.Normalize(Snapshot.Canonicalize(WithoutFollowUp(r!)))).ToArray()),
            };
        }
        await Verify(result.ToJsonString(Json.Web), "json");
    }

    [Fact]
    public async Task Pending_actions_leave_out_what_gives_no_task_at_contracting()
    {
        var admin = fixture.Factory.ClientFor(Seed.Admin);
        // the inbox's contracting tasks come only from markets still in contracting (web task-inbox.ts)
        async Task<string> WithMarkets(string name, params string[] stages)
        {
            var id = await InDirectionC(name, change: p => p["dao"]!["stage"] = "CONTRACTING", direction: Seed.DirectionB, division: Seed.DivisionB);
            await ProjectApi.Patch(admin, id, p =>
            {
                var lot = p["dao"]!["lots"]!.AsArray()[0]!["id"]!.DeepClone();
                p["markets"] = new JsonArray(stages.Select((stage, i) => (JsonNode)new JsonObject
                {
                    ["id"] = "",
                    ["reference"] = $"M-{name.Replace(" ", "")}{i}/2026",
                    ["stage"] = stage,
                    ["lots"] = new JsonArray(new JsonObject { ["id"] = i == 0 ? lot : lot.DeepClone() }),
                    ["contract"] = new JsonObject { ["content"] = "", ["signedByST"] = true },
                }).ToArray());
            });
            return id;
        }
        var allExecuting = await WithMarkets("Pending all executing", "EXECUTION");
        var mixed = await WithMarkets("Pending mixed", "EXECUTION", "CONTRACTING");

        var rows = (await Json.Read(await admin.GetAsync("/api/projects/pending-action-projects"))).AsArray();
        Assert.DoesNotContain(rows, r => r!["id"]!.GetValue<string>() == allExecuting);
        var kept = Assert.Single(rows, r => r!["id"]!.GetValue<string>() == mixed)!;
        Assert.Equal(["CONTRACTING"], kept["markets"]!.AsArray().Select(m => m!["stage"]!.GetValue<string>()).ToArray());
    }

    [Fact]
    public async Task Process_overview()
    {
        var st = fixture.Factory.ClientFor(Seed.St);
        var admin = fixture.Factory.ClientFor(Seed.Admin);
        string[] stages = { "ELABORATION", "ELABORATION", "TENDERING", "CLOSED" };
        for (var i = 0; i < stages.Length; i++)
        {
            // initiated by a user of D, in D (the overview groups by the initiator's division)
            // filed by an Admin for that user (pm-1 is in direction A: only an Admin may place it in D, A14-09)
            var id = await ProjectApi.Create(admin, $"Overview {i}", Seed.StD, Seed.DirectionD, Seed.DivisionD);
            await ProjectApi.Patch(admin, id, p => p["dao"]!["stage"] = stages[i]);
        }
        // and one in D initiated from A, which the overview does not count
        await ProjectApi.Create(admin, "Overview initiated elsewhere", Seed.St, Seed.DirectionD, Seed.DivisionD);
        var snap = new Snapshot();
        var result = new JsonObject();
        foreach (var query in new[] { "directionId=dir-d&divisionId=div-d", "directionId=dir-d&divisionId=div-a", "directionId=dir-d", "divisionId=div-d", "", "directionId=&divisionId=" })
            result[query == "" ? "(no parameters)" : query] = await snap.Of(await admin.GetAsync($"/api/projects/process-overview?{query}"), RoundProcessingTime);
        result["as an ST of direction B (no access to D)"] = await snap.Of(await fixture.Factory.ClientFor(Seed.OtherSt).GetAsync("/api/projects/process-overview?directionId=dir-d&divisionId=div-d"), RoundProcessingTime);
        result["as an ST of direction D"] = await snap.Of(await fixture.Factory.ClientFor(Seed.StD).GetAsync("/api/projects/process-overview?directionId=dir-d&divisionId=div-d"), RoundProcessingTime);
        await Verify(result.ToJsonString(Json.Web), "json");
    }

    // the average is (UpdatedAt - CreatedAt) of a project closed milliseconds after creation: clock noise
    private static JsonNode? RoundProcessingTime(JsonNode? body)
    {
        if (body is JsonObject o && o["averageProcessingTime"] is JsonValue v && v.TryGetValue(out double days))
            o["averageProcessingTime"] = Math.Round(days, 2);
        // the API lists stages in database order, which varies between runs
        if (body is JsonObject p && p["stageCounts"] is JsonObject counts)
            p["stageCounts"] = new JsonObject(counts.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => KeyValuePair.Create(kv.Key, kv.Value?.DeepClone())));
        return body;
    }

    private static MultipartFormDataContent Multipart(object project, (string name, string type, byte[] bytes)[] files, string[]? categories, bool rawProject = false, string? rawJson = null)
    {
        var form = new MultipartFormDataContent { { new StringContent(rawJson ?? JsonSerializer.Serialize(project, Json.Web)), "ProjectData" } };
        foreach (var f in files)
        {
            var content = new ByteArrayContent(f.bytes);
            if (f.type != "") content.Headers.ContentType = new MediaTypeHeaderValue(f.type); // "" = no Content-Type header
            form.Add(content, "Documents", f.name);
        }
        foreach (var c in categories ?? []) form.Add(new StringContent(c), "DocumentCategories");
        return form;
    }

    private static object Project(string title, string? initiator = Seed.St) => new
    {
        projectMasterId = Seed.ProjectMaster,
        initiatorId = initiator,
        directionId = Seed.DirectionA,
        divisionId = Seed.DivisionA,
        dao = new { title, description = "", stage = "ELABORATION", priority = "Moyenne", nature = "Travaux", passationMode = "AO", expectedLaunchDate = "2026-04-01", lots = new[] { new { lotNumber = "1", title = "Lot", description = "", estimatedBudget = 10 } } },
    };

    private static readonly byte[] Pdf = "%PDF-1.4 test"u8.ToArray();

    [Fact]
    public async Task Create_with_documents()
    {
        var st = fixture.Factory.ClientFor(Seed.St);
        var snap = new Snapshot();
        var result = new JsonObject();
        async Task post(string name, MultipartFormDataContent form, HttpClient? client = null)
            => result[name] = await snap.Of(await (client ?? st).PostAsync("/api/projects/with-documents", form));

        var first = await st.PostAsync("/api/projects/with-documents", Multipart(Project("Avec documents"), new[] { ("CPS.pdf", "application/pdf", Pdf), ("RC.pdf", "application/pdf", Pdf) }, new[] { "CPS", "RC" }));
        var firstText = await first.Content.ReadAsStringAsync();
        var created = first.IsSuccessStatusCode ? JsonNode.Parse(firstText)!["id"]!.GetValue<string>() : null;
        if (created != null) snap.Id(created);
        result["two documents with matching categories"] = new JsonObject
        {
            ["status"] = $"{(int)first.StatusCode} {first.StatusCode}",
            ["body"] = snap.Normalize(Snapshot.Canonicalize(JsonNode.Parse(firstText))),
        };
        await post("no documents", Multipart(Project("Sans documents"), [], null));
        await post("documents without categories", Multipart(Project("Sans catégories"), new[] { ("CPS.pdf", "application/pdf", Pdf) }, null));
        await post("fewer categories than documents", Multipart(Project("Catégories manquantes"), new[] { ("CPS.pdf", "application/pdf", Pdf), ("RC.pdf", "application/pdf", Pdf) }, new[] { "CPS" }));
        await post("more categories than documents", Multipart(Project("Catégories en trop"), new[] { ("CPS.pdf", "application/pdf", Pdf) }, new[] { "CPS", "RC" }));
        await post("an unknown category", Multipart(Project("Catégorie inconnue"), new[] { ("CPS.pdf", "application/pdf", Pdf) }, new[] { "Nope" }));
        foreach (var category in new[] { "cps", "Note de présentation", "Avis de l’appel d’offre", "Marché", "OS", "Accord du DG", "Autre", "NoteDePresentation" })
            await post($"category spelled {category}", Multipart(Project($"Catégorie {category}"), new[] { ("a.pdf", "application/pdf", Pdf) }, new[] { category }));
        await post("an empty file", Multipart(Project("Fichier vide"), new[] { ("vide.pdf", "application/pdf", Array.Empty<byte>()) }, new[] { "CPS" }));
        await post("an executable", Multipart(Project("Exécutable"), new[] { ("run.exe", "application/x-msdownload", Pdf) }, new[] { "Autre" }));
        await post("a file without a mime type", Multipart(Project("Sans type"), new[] { ("a.pdf", "", Pdf) }, new[] { "CPS" }));
        await post("project data that is not JSON", Multipart(null!, [], null, rawJson: "not json"));
        await post("project data 'null'", Multipart(null!, [], null, rawJson: "null"));
        await post("no project title", Multipart(Project(""), [], null));
        await post("a 201-character title", Multipart(Project(new string('t', 201)), [], null));
        await post("no initiator", Multipart(Project("Sans initiateur", initiator: null), [], null));
        await post("anonymous", Multipart(Project("Anonyme"), [], null), fixture.Factory.CreateClient());

        if (created != null)
        {
            var documents = await snap.Of(await st.GetAsync($"/api/documents/dao/{created}"));
            result["GET /api/documents/dao/{id} afterwards"] = documents;
        }
        await Verify(result.ToJsonString(Json.Web), "json");
    }

    [Fact]
    public async Task Delete_removes_the_project_with_everything_that_hangs_off_it()
    {
        var st = fixture.Factory.ClientFor(Seed.St);
        var admin = fixture.Factory.ClientFor(Seed.Admin);

        // a project with documents, bids, an awarded lot with its market, a revision and history
        var form = Multipart(Project("À supprimer entièrement"), new[] { ("CPS.pdf", "application/pdf", Pdf), ("RC.pdf", "application/pdf", Pdf) }, new[] { "CPS", "RC" });
        var id = JsonNode.Parse(await (await st.PostAsync("/api/projects/with-documents", form)).Content.ReadAsStringAsync())!["id"]!.GetValue<string>();
        await ProjectApi.Patch(admin, id, p =>
        {
            var lot = p["dao"]!["lots"]![0]!;
            lot["bids"]!.AsArray().Add(new JsonObject { ["id"] = "", ["lotId"] = "", ["companyName"] = "Alpha", ["taxId"] = "001", ["amount"] = 10, ["executionTimeframe"] = "1 Mois", ["submissionDate"] = "2026-03-01T00:00:00", ["observations"] = "" });
            p["dao"]!["revisions"]!.AsArray().Add(new JsonObject { ["userId"] = Seed.Sm, ["from"] = "SM", ["comment"] = "À revoir", ["date"] = "2026-04-15T10:00:00Z", ["treated"] = false });
        });
        await ProjectApi.Patch(admin, id, p =>
        {
            var lot = p["dao"]!["lots"]![0]!;
            lot["awardedBidId"] = lot["bids"]![0]!["id"]!.DeepClone();
            p["markets"] = new JsonArray(new JsonObject
            {
                ["id"] = "",
                ["reference"] = "M-DEL/2026",
                ["stage"] = "CONTRACTING",
                ["lots"] = new JsonArray(new JsonObject { ["id"] = lot["id"]!.DeepClone() }),
                ["contract"] = new JsonObject { ["content"] = "", ["signedByST"] = false },
            });
        });
        fixture.Factory.WithDb(db =>
        {
            db.Notifications.Add(new Notification { UserId = Seed.Sm, ActorId = Seed.St, ProjectId = id, Message = "Test" });
            db.SaveChanges();
            return 0;
        });

        int remaining() => fixture.Factory.WithDb(db =>
        {
            var daoId = db.Daos.Where(d => d.ProjectId == id).Select(d => d.Id).SingleOrDefault();
            var lotIds = db.Lots.Where(l => l.DaoId == daoId).Select(l => l.Id).ToList();
            return db.Projects.Count(p => p.Id == id) + db.Daos.Count(d => d.ProjectId == id) + db.Lots.Count(l => l.DaoId == daoId)
                + db.Bids.Count(b => lotIds.Contains(b.LotId)) + db.Markets.Count(m => m.Reference == "M-DEL/2026")
                + db.Revisions.Count(r => r.ReviewableId == daoId) + db.ProjectHistories.Count(h => h.ProjectId == id)
                + db.Notifications.Count(n => n.ProjectId == id) + db.Documents.Count(d => d.DocumentableId == id || d.DocumentableId == daoId);
        });

        var snap = new Snapshot();
        snap.Id(id);
        var result = new JsonObject { ["rows tied to the project before"] = remaining() > 8 };
        result["DELETE by its own ST (not an admin)"] = await snap.Of(await st.DeleteAsync($"/api/projects/{id}"));
        result["DELETE by an ST of another direction"] = await snap.Of(await fixture.Factory.ClientFor(Seed.OtherSt).DeleteAsync($"/api/projects/{id}"));
        result["still there after those"] = remaining() > 8;
        result["DELETE by Admin"] = await snap.Of(await admin.DeleteAsync($"/api/projects/{id}"));
        result["rows left"] = remaining();
        result["GET after"] = await snap.Of(await admin.GetAsync($"/api/projects/{id}/full"));
        result["DELETE again"] = await snap.Of(await admin.DeleteAsync($"/api/projects/{id}"));
        await Verify(result.ToJsonString(Json.Web), "json");
    }
}
