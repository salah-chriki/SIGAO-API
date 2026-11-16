using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using Sigao.Api.Tests.Infrastructure;
using Sigao.Api.Tests.Projects;

namespace Sigao.Api.Tests.Documents;

/// <summary>The API with dossier v2 on and per-version reviews required, on its own database.</summary>
public sealed class DocumentReviewsFixture : IAsyncLifetime
{
    public ApiFactory Factory { get; } = new("_REVIEWS", new Dictionary<string, string>
    {
        ["DocumentManagement:DossierV2Enabled"] = "true",
        ["DocumentManagement:VersionReviewsRequired"] = "true",
    });
    public Task InitializeAsync() => Factory.InitializeDatabaseAsync();
    public async Task DisposeAsync()
    {
        await Factory.DropDatabaseAsync();
        Factory.Dispose();
    }
}

[CollectionDefinition(Name)]
public sealed class DocumentReviewsCollection : ICollectionFixture<DocumentReviewsFixture>
{
    public const string Name = "api-document-reviews";
}

/// <summary>
/// Per-version reviews (document versions, step 3; decisions 1–3 of SIGAO-API/audit/DOCUMENT-VERSIONS-EVIDENCE-2026-11-16.md):
/// the stage holder decides on the current version of each piece after reading it, a « non conforme » piece sends the
/// dossier back, the next version answers each motif, and a new version never inherits a decision.
/// </summary>
[Collection(DocumentReviewsCollection.Name)]
public class DocumentReviewsTests(DocumentReviewsFixture fixture)
{
    private ApiFactory Api => fixture.Factory;

    private static MultipartFormDataContent UploadForm(string projectId, string category, byte[] bytes)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        return new MultipartFormDataContent
        {
            { file, "File", $"{category}.pdf" },
            { new StringContent($"{category}.pdf"), "Name" },
            { new StringContent(category), "Category" },
            { new StringContent(projectId), "DaoId" },
        };
    }

    private async Task<string> Upload(string projectId, string category)
    {
        var response = await Api.ClientFor(Seed.St).PostAsync("/api/documents/upload", UploadForm(projectId, category, "%PDF-1.4 v1"u8.ToArray()));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return ((JsonObject)await Json.Read(response))["document"]!["id"]!.GetValue<string>();
    }

    private async Task<HttpResponseMessage> MoveTo(string userId, string projectId, string stage)
    {
        var body = await ProjectApi.Full(Api.ClientFor(Seed.Admin), projectId);
        var from = body["dao"]!["stage"]!.GetValue<string>();
        body["dao"]!["stage"] = stage;
        // a return for correction carries its remark (WorkflowWriteGuard)
        body["history"] = (from, stage) is ("VALIDATION_SM", "ELABORATION") or ("VALIDATION_CE", "VALIDATION_SM")
            ? ProjectApi.History("DAO_RETURNED_TO_ST", stage, userId, details: "Pièces à corriger")
            : new JsonArray();
        return await Api.ClientFor(userId).PatchAsync($"/api/projects/{projectId}", Json.Body(body));
    }

    private async Task Read(string userId, string documentId) =>
        Assert.Equal(HttpStatusCode.OK, (await Api.ClientFor(userId).PostAsync($"/api/documents/{documentId}/consultations", Json.Body(new { method = "preview" }))).StatusCode);

    private Task<HttpResponseMessage> Decide(string userId, string documentId, int version, string decision, params object[] findings) =>
        Api.ClientFor(userId).PostAsync($"/api/documents/{documentId}/reviews", Json.Body(new { version, decision, findings }));

    private static object Motif(string text = "Le CPS ne fixe pas le délai d'exécution.") => new { category = "incomplete", reference = "Art. 5 du CPS", text };

    private static async Task<string> Code(HttpResponseMessage response) =>
        JsonNode.Parse(await response.Content.ReadAsStringAsync())!["error"]!["code"]!.GetValue<string>();

    /// <summary>A dossier in VALIDATION_SM with the four required pieces, uploaded by the ST.</summary>
    private async Task<(string ProjectId, Dictionary<string, string> Ids)> AtSm(string title)
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), title);
        var ids = new Dictionary<string, string>();
        foreach (var category in new[] { "AvisDeLAppelDOffre", "Rc", "Cps", "NoteDePresentation" })
            ids[category] = await Upload(projectId, category);
        Assert.Equal(HttpStatusCode.NoContent, (await MoveTo(Seed.St, projectId, "VALIDATION_SM")).StatusCode);
        return (projectId, ids);
    }

    private async Task<JsonNode> Dossier(string userId, string projectId)
    {
        var response = await Api.ClientFor(userId).GetAsync($"/api/documents/dao/{projectId}/reviews");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await Json.Read(response))["data"]!;
    }

    private static string StateOf(JsonNode dossier, string documentId) =>
        ((JsonArray)dossier["documents"]!).Single(d => d!["documentId"]!.GetValue<string>() == documentId)!["state"]!.GetValue<string>();

    [Fact]
    public async Task Only_the_stage_holder_decides_on_the_current_version_after_reading_it()
    {
        var (_, ids) = await AtSm("reviews rules");
        var cps = ids["Cps"];

        Assert.Equal("NOT_STAGE_HOLDER", await Code(await Decide(Seed.Ce, cps, 1, "approved")));
        Assert.Equal("NOT_READ", await Code(await Decide(Seed.Sm, cps, 1, "approved")));
        await Read(Seed.Sm, cps);
        Assert.Equal("VERSION_CHANGED", await Code(await Decide(Seed.Sm, cps, 2, "approved")));

        var noMotif = await Decide(Seed.Sm, cps, 1, "rejected");
        Assert.Equal(HttpStatusCode.BadRequest, noMotif.StatusCode);
        var approvedWithMotif = await Decide(Seed.Sm, cps, 1, "approved", Motif());
        Assert.Equal(HttpStatusCode.BadRequest, approvedWithMotif.StatusCode);
        var shortText = await Decide(Seed.Sm, cps, 1, "rejected", Motif("non"));
        Assert.Equal(HttpStatusCode.BadRequest, shortText.StatusCode);

        var decided = await Decide(Seed.Sm, cps, 1, "rejected", Motif());
        Assert.Equal(HttpStatusCode.Created, decided.StatusCode);
        var review = (await Json.Read(decided))["data"]!;
        Assert.Equal("rejected", review["decision"]!.GetValue<string>());
        Assert.Equal("motif", review["findings"]![0]!["kind"]!.GetValue<string>());
        Assert.Equal("Art. 5 du CPS", review["findings"]![0]!["reference"]!.GetValue<string>());

        // outside the dossier's scope: refused before any rule
        Assert.Equal(HttpStatusCode.Forbidden, (await Decide(Seed.OtherSt, cps, 1, "approved")).StatusCode);
    }

    [Fact]
    public async Task A_rejected_piece_goes_back_and_the_next_version_answers_the_motif()
    {
        var (projectId, ids) = await AtSm("reviews cycle");
        var cps = ids["Cps"];
        foreach (var id in ids.Values) await Read(Seed.Sm, id);
        foreach (var (category, id) in ids.Where(p => p.Key != "Cps"))
            Assert.Equal(HttpStatusCode.Created, (await Decide(Seed.Sm, id, 1, "approved")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await Decide(Seed.Sm, cps, 1, "rejected", Motif())).StatusCode);

        var dossier = await Dossier(Seed.Ce, projectId);
        Assert.Equal("rejected", StateOf(dossier, cps));
        Assert.Equal("approved", StateOf(dossier, ids["Rc"]));

        // no forward move past a « non conforme » piece
        var forward = await MoveTo(Seed.Sm, projectId, "VALIDATION_CE");
        Assert.Equal(HttpStatusCode.Conflict, forward.StatusCode);
        Assert.Equal("DOCUMENTS_REJECTED", await Code(forward));
        Assert.Equal(HttpStatusCode.NoContent, (await MoveTo(Seed.Sm, projectId, "ELABORATION")).StatusCode);

        // resubmitting needs an answer, and an answer needs a new version
        var resubmit = await MoveTo(Seed.St, projectId, "VALIDATION_SM");
        Assert.Equal("FINDINGS_UNANSWERED", await Code(resubmit));
        var findingId = (await Dossier(Seed.St, projectId))["reviews"]!.AsArray()
            .Single(r => r!["documentId"]!.GetValue<string>() == cps)!["findings"]![0]!["id"]!.GetValue<string>();
        var early = await Api.ClientFor(Seed.St).PostAsync($"/api/documents/findings/{findingId}/answer", Json.Body(new { text = "Délai ajouté à l'article 5." }));
        Assert.Equal("NO_NEW_VERSION", await Code(early));

        var file = new ByteArrayContent("%PDF-1.4 cps v2"u8.ToArray());
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        Assert.Equal(HttpStatusCode.OK, (await Api.ClientFor(Seed.St).PutAsync($"/api/documents/{cps}/replace-file",
            new MultipartFormDataContent { { file, "File", "cps-v2.pdf" } })).StatusCode);
        var answered = await Api.ClientFor(Seed.St).PostAsync($"/api/documents/findings/{findingId}/answer", Json.Body(new { text = "Délai ajouté à l'article 5." }));
        Assert.Equal(HttpStatusCode.OK, answered.StatusCode);
        Assert.Equal(2, (await Json.Read(answered))["data"]!["respondedWithVersion"]!.GetValue<int>());
        Assert.Equal(HttpStatusCode.NoContent, (await MoveTo(Seed.St, projectId, "VALIDATION_SM")).StatusCode);

        // version 2 starts « en attente d'examen »; the untouched pieces keep their decision
        dossier = await Dossier(Seed.Sm, projectId);
        Assert.Equal("pending", StateOf(dossier, cps));
        Assert.Equal("approved", StateOf(dossier, ids["Rc"]));
        var undecided = await MoveTo(Seed.Sm, projectId, "VALIDATION_CE");
        Assert.Equal("DOCUMENTS_NOT_READ", await Code(undecided)); // v2 not read yet
        await Read(Seed.Sm, cps);
        Assert.Equal("DOCUMENTS_NOT_REVIEWED", await Code(await MoveTo(Seed.Sm, projectId, "VALIDATION_CE")));

        // a réserve does not block: the CE sees it
        Assert.Equal(HttpStatusCode.Created, (await Decide(Seed.Sm, cps, 2, "approved_with_reservations",
            new { category = "clerical", text = "Corriger la date en page 3." })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await MoveTo(Seed.Sm, projectId, "VALIDATION_CE")).StatusCode);
        var atCe = ((JsonArray)(await Dossier(Seed.Ce, projectId))["documents"]!).Single(d => d!["documentId"]!.GetValue<string>() == cps)!;
        Assert.Equal("pending", atCe["state"]!.GetValue<string>());
        Assert.Equal("approved_with_reservations", atCe["lastDecision"]!["decision"]!.GetValue<string>());
        Assert.Equal(1, atCe["openFindings"]!.GetValue<int>());
    }

    [Fact]
    public async Task A_return_names_a_rejected_piece_or_a_missing_one()
    {
        var (projectId, _) = await AtSm("reviews return");

        var bare = await MoveTo(Seed.Sm, projectId, "ELABORATION");
        Assert.Equal(HttpStatusCode.Conflict, bare.StatusCode);
        Assert.Equal("RETURN_WITHOUT_FINDING", await Code(bare));

        var present = await Api.ClientFor(Seed.Sm).PostAsync($"/api/documents/dao/{projectId}/missing-pieces",
            Json.Body(new { category = "Cps", text = "Le CPS manque." }));
        Assert.Equal("PIECE_PRESENT", await Code(present));
        var missing = await Api.ClientFor(Seed.Sm).PostAsync($"/api/documents/dao/{projectId}/missing-pieces",
            Json.Body(new { category = "AccordDg", text = "Joindre l'accord du DG." }));
        Assert.Equal(HttpStatusCode.Created, missing.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await MoveTo(Seed.Sm, projectId, "ELABORATION")).StatusCode);

        // the missing piece is answered once it is in the dossier
        var findingId = (await Json.Read(missing))["data"]!["id"]!.GetValue<string>();
        Assert.Equal("FINDINGS_UNANSWERED", await Code(await MoveTo(Seed.St, projectId, "VALIDATION_SM")));
        var tooEarly = await Api.ClientFor(Seed.St).PostAsync($"/api/documents/findings/{findingId}/answer", Json.Body(new { text = "Accord joint." }));
        Assert.Equal("PIECE_STILL_MISSING", await Code(tooEarly));
        await Upload(projectId, "AccordDg");
        Assert.Equal(HttpStatusCode.OK, (await Api.ClientFor(Seed.St).PostAsync($"/api/documents/findings/{findingId}/answer", Json.Body(new { text = "Accord joint." }))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await MoveTo(Seed.St, projectId, "VALIDATION_SM")).StatusCode);
    }

    [Fact]
    public async Task A_reviewer_never_decides_on_a_version_they_uploaded()
    {
        var (projectId, _) = await AtSm("reviews own version");
        // the SM may add documents at VALIDATION_SM: a piece they put in is not theirs to review
        var response = await Api.ClientFor(Seed.Sm).PostAsync("/api/documents/upload", UploadForm(projectId, "Autre", "%PDF-1.4 by SM"u8.ToArray()));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var own = ((JsonObject)await Json.Read(response))["document"]!["id"]!.GetValue<string>();

        Assert.Equal("OWN_VERSION", await Code(await Decide(Seed.Sm, own, 1, "approved")));
    }

    [Fact]
    public async Task The_SB_reviews_only_the_pieces_that_carry_the_estimation()
    {
        var (projectId, ids) = await AtSm("reviews sb");
        foreach (var id in ids.Values) await Read(Seed.Sm, id);
        foreach (var id in ids.Values) Assert.Equal(HttpStatusCode.Created, (await Decide(Seed.Sm, id, 1, "approved")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await MoveTo(Seed.Sm, projectId, "VALIDATION_CE")).StatusCode);
        foreach (var id in ids.Values) await Read(Seed.Ce, id);
        foreach (var id in ids.Values) Assert.Equal(HttpStatusCode.Created, (await Decide(Seed.Ce, id, 1, "approved")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await MoveTo(Seed.Ce, projectId, "VALIDATION_ESTIMATION_SB")).StatusCode);

        await Read(Seed.Sb, ids["Rc"]);
        Assert.Equal("NOT_REVIEWED_AT_STAGE", await Code(await Decide(Seed.Sb, ids["Rc"], 1, "approved")));
        var dossier = await Dossier(Seed.Sb, projectId);
        Assert.Equal("pending", StateOf(dossier, ids["Cps"]));
        Assert.Null(((JsonArray)dossier["documents"]!).Single(d => d!["documentId"]!.GetValue<string>() == ids["Rc"])!["state"]);
    }
}
