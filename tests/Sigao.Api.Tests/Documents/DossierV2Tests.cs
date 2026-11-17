using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using sigao.api.Data;
using sigao.api.Models;
using Sigao.Api.Tests.Infrastructure;
using Sigao.Api.Tests.Projects;

namespace Sigao.Api.Tests.Documents;

/// <summary>
/// "Documents du DAO" v2 (ux-audit phase 3): with DocumentManagement:DossierV2Enabled on, the server enforces who may
/// change documents at each stage, the required pieces before submitting, the validators' reads (per file version)
/// before moving the DAO on, and lets the SM fix files of an inactive uploader with a reason. Document events are
/// written to AuditLogs. The flag-off behaviour is the existing characterization suite, unchanged.
/// </summary>
[Collection(DossierV2Collection.Name)]
public class DossierV2Tests(DossierV2Fixture fixture)
{
    private ApiFactory Api => fixture.Factory;

    private static MultipartFormDataContent UploadForm(string projectId, string category, string fileName)
    {
        var file = new ByteArrayContent("%PDF-1.4 dossier"u8.ToArray());
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        return new MultipartFormDataContent
        {
            { file, "File", fileName },
            { new StringContent(fileName), "Name" },
            { new StringContent(category), "Category" },
            { new StringContent(projectId), "DaoId" },
        };
    }

    private async Task<string> Upload(string userId, string projectId, string category)
    {
        var response = await Api.ClientFor(userId).PostAsync("/api/documents/upload", UploadForm(projectId, category, $"{category}.pdf"));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return ((JsonObject)await Json.Read(response))["document"]!["id"]!.GetValue<string>();
    }

    private async Task<HttpResponseMessage> MoveTo(string userId, string projectId, string stage)
    {
        var body = await ProjectApi.Full(Api.ClientFor(Seed.Admin), projectId);
        body["dao"]!["stage"] = stage;
        body["history"] = new JsonArray();
        return await Api.ClientFor(userId).PatchAsync($"/api/projects/{projectId}", Json.Body(body));
    }

    private async Task Read(string userId, string documentId, string method = "preview")
    {
        var response = await Api.ClientFor(userId).PostAsync($"/api/documents/{documentId}/consultations", Json.Body(new { method }));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // Json.Read throws on error statuses: the refusals are read raw
    private static async Task<JsonNode> Error(HttpResponseMessage response) =>
        JsonNode.Parse(await response.Content.ReadAsStringAsync())!["error"]!;

    private static async Task<string> ErrorCode(HttpResponseMessage response) =>
        (await Error(response))["code"]!.GetValue<string>();

    private async Task<Dictionary<string, string>> CompleteDossier(string projectId) => new()
    {
        ["Avis"] = await Upload(Seed.St, projectId, "AvisDeLAppelDOffre"),
        ["Rc"] = await Upload(Seed.St, projectId, "Rc"),
        ["Cps"] = await Upload(Seed.St, projectId, "Cps"),
        ["Note"] = await Upload(Seed.St, projectId, "NoteDePresentation"),
    };

    [Fact]
    public async Task Only_the_role_that_owns_the_stage_changes_documents()
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), "v2 stage rights");

        var bySm = await Api.ClientFor(Seed.Sm).PostAsync("/api/documents/upload", UploadForm(projectId, "Cps", "cps.pdf"));
        Assert.Equal(HttpStatusCode.Forbidden, bySm.StatusCode);
        Assert.Equal("STAGE_LOCKED", await ErrorCode(bySm));

        var cps = (await CompleteDossier(projectId))["Cps"];
        Assert.Equal(HttpStatusCode.NoContent, (await MoveTo(Seed.St, projectId, "EXAMEN_SM")).StatusCode);

        // at EXAMEN_SM the ST may no longer edit its own file
        var patch = await Api.ClientFor(Seed.St).PatchAsync($"/api/documents/{cps}", Json.Body(new { name = "renamed.pdf" }));
        Assert.Equal(HttpStatusCode.Forbidden, patch.StatusCode);
        Assert.Equal("STAGE_LOCKED", await ErrorCode(patch));
        var delete = await Api.ClientFor(Seed.St).DeleteAsync($"/api/documents/{cps}");
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
    }

    [Fact]
    public async Task A_piece_is_one_document_and_a_new_file_is_its_next_version()
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), "v2 one document per piece");
        var st = Api.ClientFor(Seed.St);
        var cps = await Upload(Seed.St, projectId, "Cps");

        // a second CPS is refused, and the answer names the document to version instead
        var second = await st.PostAsync("/api/documents/upload", UploadForm(projectId, "Cps", "cps-bis.pdf"));
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("CATEGORY_HAS_DOCUMENT", await ErrorCode(second));
        Assert.Equal(cps, (await Error(second))["documentId"]!.GetValue<string>());

        // nor can another file be moved into the piece
        var rc = await Upload(Seed.St, projectId, "Rc");
        var moved = await st.PatchAsync($"/api/documents/{rc}", Json.Body(new { category = "Cps" }));
        Assert.Equal(HttpStatusCode.Conflict, moved.StatusCode);
        Assert.Equal("CATEGORY_HAS_DOCUMENT", await ErrorCode(moved));

        // the new file is the CPS's next version
        var file = new ByteArrayContent("%PDF-1.4 v2"u8.ToArray());
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        var replaced = await st.PutAsync($"/api/documents/{cps}/replace-file", new MultipartFormDataContent { { file, "File", "cps-bis.pdf" } });
        Assert.Equal(HttpStatusCode.OK, replaced.StatusCode);
        Assert.Equal(2, Api.WithDb(db => db.Documents.Single(d => d.Id == cps).FileVersion));
        Assert.Equal(1, Api.WithDb(db => db.Documents.Count(d => d.DocumentableId == projectId && d.Category == DocumentCategory.Cps)));

        // « Autres documents » alone gathers several files
        await Upload(Seed.St, projectId, "Autre");
        await Upload(Seed.St, projectId, "Autre");

        // once the CPS is withdrawn, the piece takes a new document again
        var withdrawn = await st.DeleteAsync($"/api/documents/{cps}?reason={Uri.EscapeDataString("Mauvais dossier")}");
        Assert.True(withdrawn.IsSuccessStatusCode, $"{(int)withdrawn.StatusCode} {await withdrawn.Content.ReadAsStringAsync()}");
        await Upload(Seed.St, projectId, "Cps");
    }

    [Fact]
    public async Task Submitting_needs_every_required_piece()
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), "v2 required pieces");
        var cps = await Upload(Seed.St, projectId, "Cps");

        // replacing the file bumps its version
        var file = new ByteArrayContent("%PDF-1.4 cps v2"u8.ToArray());
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        var replaced = await Api.ClientFor(Seed.St).PutAsync($"/api/documents/{cps}/replace-file", new MultipartFormDataContent { { file, "File", "cps-v2.pdf" } });
        Assert.Equal(HttpStatusCode.OK, replaced.StatusCode);
        Assert.Equal(2, Api.WithDb(db => db.Documents.AsNoTracking().Single(d => d.Id == cps).FileVersion));

        var refused = await MoveTo(Seed.St, projectId, "EXAMEN_SM");
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        var error = await Error(refused);
        Assert.Equal("DOSSIER_INCOMPLETE", error["code"]!.GetValue<string>());
        Assert.Equal(["Avis de l'appel d'offres", "RC", "Note de présentation"], error["items"]!.AsArray().Select(i => i!.GetValue<string>()));

        await Upload(Seed.St, projectId, "AvisDeLAppelDOffre");
        await Upload(Seed.St, projectId, "Rc");
        await Upload(Seed.St, projectId, "NoteDePresentation");
        Assert.Equal(HttpStatusCode.NoContent, (await MoveTo(Seed.St, projectId, "EXAMEN_SM")).StatusCode);
    }

    [Fact]
    public async Task Validators_must_read_the_current_version_of_each_required_piece()
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), "v2 reads");
        var docs = await CompleteDossier(projectId);
        await Upload(Seed.St, projectId, "Autre"); // optional: never needs reading
        Assert.Equal(HttpStatusCode.NoContent, (await MoveTo(Seed.St, projectId, "EXAMEN_SM")).StatusCode);

        // SM: blocked until all four are read
        var refused = await MoveTo(Seed.Sm, projectId, "VALIDATION_CE");
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("DOCUMENTS_NOT_READ", await ErrorCode(refused));
        foreach (var id in docs.Values) await Read(Seed.Sm, id);
        await Read(Seed.Sm, docs["Cps"]); // reading twice keeps one record
        Assert.Equal(HttpStatusCode.NoContent, (await MoveTo(Seed.Sm, projectId, "VALIDATION_CE")).StatusCode);

        // CE: reads at its own stage; the SM's reads don't count
        Assert.Equal(HttpStatusCode.Conflict, (await MoveTo(Seed.Ce, projectId, "VALIDATION_ESTIMATION_SB")).StatusCode);
        foreach (var id in docs.Values) await Read(Seed.Ce, id, id == docs["Note"] ? "download" : "preview");

        Assert.Equal(HttpStatusCode.NoContent, (await MoveTo(Seed.Ce, projectId, "VALIDATION_ESTIMATION_SB")).StatusCode);
    }

    [Fact]
    public async Task Replacing_with_another_format_keeps_the_name_and_takes_the_new_extension()
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), "v2 replace format");
        var cps = await Upload(Seed.St, projectId, "Cps");
        var docx = new ByteArrayContent("PK\u0003\u0004 docx"u8.ToArray()); // a ZIP local header, as every .docx starts
        docx.Headers.ContentType = new MediaTypeHeaderValue("application/vnd.openxmlformats-officedocument.wordprocessingml.document");
        var replaced = await Api.ClientFor(Seed.St).PutAsync($"/api/documents/{cps}/replace-file", new MultipartFormDataContent { { docx, "File", "CPS final.DOCX" } });
        Assert.Equal(HttpStatusCode.OK, replaced.StatusCode);

        var list = (JsonObject)await Json.Read(await Api.ClientFor(Seed.St).GetAsync($"/api/documents/dao/{projectId}"));
        var row = list["data"]!.AsArray().Single(d => d!["id"]!.GetValue<string>() == cps)!;
        Assert.Equal("Cps.docx", row["name"]!.GetValue<string>());
        Assert.Equal(2, row["fileVersion"]!.GetValue<int>());
    }

    [Theory]
    [InlineData("CPS.pdf", "x.pdf", "CPS.pdf")]
    [InlineData("CPS.pdf", "x.PDF", "CPS.pdf")]
    [InlineData("CPS.pdf", "x.docx", "CPS.docx")]
    [InlineData("CPS", "x.xlsx", "CPS.xlsx")]
    [InlineData("CPS v1.2.doc", "x.docx", "CPS v1.2.docx")]
    [InlineData("CPS.pdf", "sans-extension", "CPS.pdf")]
    public void The_new_extension_replaces_the_old_one(string name, string uploaded, string expected) =>
        Assert.Equal(expected, sigao.api.Services.DocumentManagementService.WithExtensionOf(name, uploaded));

    [Fact]
    public async Task Replacing_a_file_resets_its_reads()
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), "v2 replace resets");
        var docs = await CompleteDossier(projectId);
        Assert.Equal(HttpStatusCode.NoContent, (await MoveTo(Seed.St, projectId, "EXAMEN_SM")).StatusCode);
        foreach (var id in docs.Values) await Read(Seed.Sm, id);

        // a new file version (the replace endpoint's bump is covered above; here only the reads matter)
        using (var scope = Api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var cps = await db.Documents.SingleAsync(d => d.Id == docs["Cps"]);
            cps.FileVersion += 1;
            await db.SaveChangesAsync();
        }

        var refused = await MoveTo(Seed.Sm, projectId, "VALIDATION_CE");
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        var error = await Error(refused);
        Assert.Equal(["Cps.pdf"], error["items"]!.AsArray().Select(i => i!.GetValue<string>()));

        await Read(Seed.Sm, docs["Cps"]);
        Assert.Equal(HttpStatusCode.NoContent, (await MoveTo(Seed.Sm, projectId, "VALIDATION_CE")).StatusCode);

        var list = (JsonObject)await Json.Read(await Api.ClientFor(Seed.Ce).GetAsync($"/api/documents/dao/{projectId}/consultations"));
        var cpsReads = list["data"]!.AsArray().Where(c => c!["documentId"]!.GetValue<string>() == docs["Cps"]).ToList();
        Assert.Equal([1, 2], cpsReads.Select(c => c!["fileVersion"]!.GetValue<int>()).OrderBy(v => v));
        Assert.All(cpsReads, c => Assert.Equal("SM", c!["userRole"]!.GetValue<string>()));

        // ?mine=current: what still counts for the caller (the DAO is now at VALIDATION_CE: nothing yet for the CE)
        var mine = (JsonObject)await Json.Read(await Api.ClientFor(Seed.Ce).GetAsync($"/api/documents/dao/{projectId}/consultations?mine=current"));
        Assert.Empty(mine["data"]!.AsArray());
        await Read(Seed.Ce, docs["Rc"]);
        mine = (JsonObject)await Json.Read(await Api.ClientFor(Seed.Ce).GetAsync($"/api/documents/dao/{projectId}/consultations?mine=current"));
        Assert.Equal([docs["Rc"]], mine["data"]!.AsArray().Select(c => c!["documentId"]!.GetValue<string>()));
    }

    [Fact]
    public async Task The_SM_fixes_files_of_an_inactive_uploader_and_gives_a_reason_to_delete()
    {
        const string leaver = "user-st-leaver";
        using (var scope = Api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            if (!await db.Users.AnyAsync(u => u.Id == leaver))
            {
                db.Users.Add(new User { Id = leaver, FullName = "ST leaver", Email = $"{leaver}@sigao.test", PasswordHash = "x", Role = "ST", IsActive = true, DirectionId = Seed.DirectionA, DivisionId = Seed.DivisionA });
                db.UserProjectAccess.Add(new UserProjectAccess { Id = $"acc-{leaver}", UserId = leaver, DirectionId = Seed.DirectionA });
                await db.SaveChangesAsync();
            }
        }
        var projectId = await ProjectApi.Create(Api.ClientFor(leaver), "v2 inactive uploader", initiator: leaver);
        var rc = await Upload(leaver, projectId, "Rc");
        var cps = await Upload(leaver, projectId, "Cps");
        await Upload(leaver, projectId, "AvisDeLAppelDOffre");
        await Upload(leaver, projectId, "NoteDePresentation");
        Assert.Equal(HttpStatusCode.NoContent, (await MoveTo(leaver, projectId, "EXAMEN_SM")).StatusCode);

        // while the uploader is active, the SM can't touch the file
        Assert.Equal(HttpStatusCode.Forbidden, (await Api.ClientFor(Seed.Sm).PatchAsync($"/api/documents/{rc}", Json.Body(new { name = "rc.pdf" }))).StatusCode);

        using (var scope = Api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            (await db.Users.SingleAsync(u => u.Id == leaver)).IsActive = false;
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.OK, (await Api.ClientFor(Seed.Sm).PatchAsync($"/api/documents/{rc}", Json.Body(new { name = "RC corrigé.pdf" }))).StatusCode);
        var noReason = await Api.ClientFor(Seed.Sm).DeleteAsync($"/api/documents/{cps}");
        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);
        Assert.Equal("REASON_REQUIRED", await ErrorCode(noReason));
        Assert.Equal(HttpStatusCode.OK, (await Api.ClientFor(Seed.Sm).DeleteAsync($"/api/documents/{cps}?reason=Mauvais%20fichier")).StatusCode);

        // another role still can't
        Assert.Equal(HttpStatusCode.Forbidden, (await Api.ClientFor(Seed.Ce).PatchAsync($"/api/documents/{rc}", Json.Body(new { name = "x.pdf" }))).StatusCode);

        var audit = Api.WithDb(db => db.AuditLogs.AsNoTracking().Where(a => a.ResourceId == cps || a.ResourceId == rc).OrderBy(a => a.Timestamp).ToList());
        Assert.Equal(["Document.Upload", "Document.Upload", "Document.Update", "Document.Delete"], audit.Select(a => a.Operation));
        Assert.Contains("Mauvais fichier", audit.Last().Metadata);
        Assert.Equal("SM", audit.Last().UserRole);
    }

    private static MultipartFormDataContent RawUpload(string projectId, string fileName, string? contentType, byte[] bytes)
    {
        var file = new ByteArrayContent(bytes);
        if (contentType != null) file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        return new MultipartFormDataContent
        {
            { file, "File", fileName },
            { new StringContent(fileName), "Name" },
            { new StringContent("Autre"), "Category" },
            { new StringContent(projectId), "DaoId" },
        };
    }

    [Fact]
    public async Task A_refused_file_is_the_callers_error_and_says_why()
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), "v2 refused files");
        var st = Api.ClientFor(Seed.St);
        var bytes = "PK\u0003\u0004 dossier"u8.ToArray(); // a ZIP local header, as every .docx starts

        // not a dossier format, whatever type the caller declares
        var zip = await st.PostAsync("/api/documents/upload", RawUpload(projectId, "plans.zip", "application/zip", bytes));
        Assert.Equal(HttpStatusCode.BadRequest, zip.StatusCode);
        Assert.Equal("INVALID_FILE_TYPE", await ErrorCode(zip));
        var disguised = await st.PostAsync("/api/documents/upload", RawUpload(projectId, "outil.exe", "application/pdf", bytes));
        Assert.Equal(HttpStatusCode.BadRequest, disguised.StatusCode);

        var tooBig = await st.PostAsync("/api/documents/upload", RawUpload(projectId, "gros.pdf", "application/pdf", new byte[10 * 1024 * 1024 + 1]));
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, tooBig.StatusCode);
        Assert.Equal("FILE_TOO_LARGE", await ErrorCode(tooBig));

        // a workstation without Office sends Word files with no type, or a generic one: accepted by extension
        foreach (var declared in new[] { null, "application/octet-stream" })
        {
            var docx = await st.PostAsync("/api/documents/upload", RawUpload(projectId, "CPS.docx", declared, bytes));
            Assert.Equal(HttpStatusCode.Created, docx.StatusCode);
            Assert.Equal("application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                ((JsonObject)await Json.Read(docx))["document"]!["type"]!.GetValue<string>());
        }

        // nothing refused was kept
        Assert.Equal(2, Api.WithDb(db => db.Documents.AsNoTracking().Count(d => d.DocumentableId == projectId)));

        // replacing with a refused file: 400 with the reason, the document untouched
        var cps = await Upload(Seed.St, projectId, "Cps");
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
        var replaced = await st.PutAsync($"/api/documents/{cps}/replace-file", new MultipartFormDataContent { { file, "File", "cps.zip" } });
        Assert.Equal(HttpStatusCode.BadRequest, replaced.StatusCode);
        Assert.Equal(1, Api.WithDb(db => db.Documents.AsNoTracking().Single(d => d.Id == cps).FileVersion));

        // an unknown document is "not found", not a server fault
        var missing = await st.PatchAsync("/api/documents/does-not-exist", Json.Body(new { name = "x.pdf" }));
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task A_document_history_lists_its_versions_changes_and_reads_with_who_did_them()
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), "v2 history");
        var ids = await CompleteDossier(projectId);
        var cps = ids["Cps"];

        var file = new ByteArrayContent("%PDF-1.4 cps v2"u8.ToArray());
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        Assert.Equal(HttpStatusCode.OK, (await Api.ClientFor(Seed.St).PutAsync($"/api/documents/{cps}/replace-file",
            new MultipartFormDataContent { { file, "File", "cps-v2.pdf" } })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Api.ClientFor(Seed.St).PatchAsync($"/api/documents/{cps}", Json.Body(new { name = "CPS final.pdf" }))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await MoveTo(Seed.St, projectId, "EXAMEN_SM")).StatusCode);
        await Read(Seed.Sm, cps, "download");

        // readable by anyone who sees the DAO, here the CE
        var response = await Api.ClientFor(Seed.Ce).GetAsync($"/api/documents/{cps}/history");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var events = (JsonArray)(await Json.Read(response))["data"]!;

        Assert.Equal(["upload", "replace", "update", "read"], events.Select(e => e!["kind"]!.GetValue<string>()));
        Assert.Equal([1, 2, null, 2], events.Select(e => e!["fileVersion"]?.GetValue<int>()));
        Assert.Equal("ST", events[0]!["userRole"]!.GetValue<string>());
        Assert.False(string.IsNullOrEmpty(events[0]!["userName"]!.GetValue<string>()));
        Assert.Equal("SM", events[3]!["userRole"]!.GetValue<string>());
        Assert.Equal("Cps.pdf", events[2]!["details"]!["before"]!["Name"]!.GetValue<string>());

        Assert.Equal(HttpStatusCode.NotFound, (await Api.ClientFor(Seed.Ce).GetAsync("/api/documents/does-not-exist/history")).StatusCode);
    }
}
