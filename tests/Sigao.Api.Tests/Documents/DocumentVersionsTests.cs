using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using sigao.api.Data;
using sigao.api.Interfaces;
using Sigao.Api.Tests.Infrastructure;
using Sigao.Api.Tests.Projects;

namespace Sigao.Api.Tests.Documents;

/// <summary>
/// Document versions, step 2 (2026-11-16): every file a document has had is kept, with its SHA-256, and deleting a
/// document withdraws it (row, files and reading records kept). Evidence: SIGAO-API/audit/DOCUMENT-VERSIONS-EVIDENCE-2026-11-16.md.
/// </summary>
[Collection(DossierV2Collection.Name)]
public class DocumentVersionsTests(DossierV2Fixture fixture)
{
    private ApiFactory Api => fixture.Factory;

    private static ByteArrayContent Pdf(byte[] bytes)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        return file;
    }

    private static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    private async Task<string> Upload(string projectId, string category, byte[] bytes)
    {
        var response = await Api.ClientFor(Seed.St).PostAsync("/api/documents/upload", new MultipartFormDataContent
        {
            { Pdf(bytes), "File", $"{category}.pdf" },
            { new StringContent($"{category}.pdf"), "Name" },
            { new StringContent(category), "Category" },
            { new StringContent(projectId), "DaoId" },
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return ((JsonObject)await Json.Read(response))["document"]!["id"]!.GetValue<string>();
    }

    private async Task Replace(string documentId, byte[] bytes) =>
        Assert.Equal(HttpStatusCode.OK, (await Api.ClientFor(Seed.St).PutAsync($"/api/documents/{documentId}/replace-file",
            new MultipartFormDataContent { { Pdf(bytes), "File", "cps-v2.pdf" } })).StatusCode);

    [Fact]
    public async Task Replacing_a_file_adds_a_version_and_keeps_the_earlier_file_with_its_hash()
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), "versions kept");
        byte[] v1 = "%PDF-1.4 cps v1"u8.ToArray(), v2 = "%PDF-1.4 cps v2, longer"u8.ToArray();
        var cps = await Upload(projectId, "Cps", v1);
        await Replace(cps, v2);

        var response = await Api.ClientFor(Seed.Ce).GetAsync($"/api/documents/{cps}/versions");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = (await Json.Read(response))["data"]!;
        Assert.Equal(2, data["currentVersion"]!.GetValue<int>());
        Assert.Equal(1, data["earliestKept"]!.GetValue<int>());
        var versions = (JsonArray)data["versions"]!;
        Assert.Equal([1, 2], versions.Select(v => v!["number"]!.GetValue<int>()));
        Assert.Equal([Sha(v1), Sha(v2)], versions.Select(v => v!["sha256"]!.GetValue<string>()));
        Assert.Equal([false, true], versions.Select(v => v!["current"]!.GetValue<bool>()));
        Assert.All(versions, v => Assert.Equal(Seed.St, v!["uploadedBy"]!.GetValue<string>()));
        Assert.All(versions, v => Assert.False(string.IsNullOrEmpty(v!["uploadedByName"]!.GetValue<string>())));

        // the first file is still served, byte for byte
        var first = await Api.ClientFor(Seed.Ce).GetAsync($"/api/documents/{cps}/versions/1/download");
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(v1, await first.Content.ReadAsByteArrayAsync());
        Assert.Equal($"\"{Sha(v1)}\"", first.Headers.ETag?.Tag);
        Assert.Equal(HttpStatusCode.NotFound, (await Api.ClientFor(Seed.Ce).GetAsync($"/api/documents/{cps}/versions/3/download")).StatusCode);
    }

    [Fact]
    public async Task Versions_are_refused_to_users_outside_the_dossier()
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), "versions scope");
        var cps = await Upload(projectId, "Cps", "%PDF-1.4 scoped"u8.ToArray());

        Assert.Equal(HttpStatusCode.Forbidden, (await Api.ClientFor(Seed.OtherSt).GetAsync($"/api/documents/{cps}/versions")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Api.ClientFor(Seed.OtherSt).GetAsync($"/api/documents/{cps}/versions/1/download")).StatusCode);
    }

    [Fact]
    public async Task Deleting_a_document_withdraws_it_and_keeps_its_files_and_reading_records()
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), "withdrawal");
        var avis = await Upload(projectId, "AvisDeLAppelDOffre", "%PDF-1.4 avis"u8.ToArray());
        Assert.Equal(HttpStatusCode.OK, (await Api.ClientFor(Seed.St).PostAsync($"/api/documents/{avis}/consultations", Json.Body(new { method = "preview" }))).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await Api.ClientFor(Seed.St).DeleteAsync($"/api/documents/{avis}?reason=Mauvais%20avis")).StatusCode);

        // out of the dossier for every ordinary read
        Assert.False(Api.WithDb(db => db.Documents.Any(d => d.Id == avis)));
        Assert.Equal(HttpStatusCode.NotFound, (await Api.ClientFor(Seed.St).GetAsync($"/api/documents/{avis}/download")).StatusCode);

        // but nothing is lost
        var row = Api.WithDb(db => db.Documents.IgnoreQueryFilters().AsNoTracking().Single(d => d.Id == avis));
        Assert.NotNull(row.WithdrawnAt);
        Assert.Equal(Seed.St, row.WithdrawnBy);
        Assert.Equal("Mauvais avis", row.WithdrawalReason);
        Assert.True(File.Exists(row.Url.TrimStart('/')), "the withdrawn document's file must stay on disk");
        Assert.Equal(1, Api.WithDb(db => db.DocumentConsultations.Count(c => c.DocumentId == avis)));
        Assert.Equal(1, Api.WithDb(db => db.DocumentVersions.Count(v => v.DocumentId == avis)));
    }

    [Fact]
    public async Task A_withdrawal_always_says_why()
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), "withdrawal reason");
        var other = await Upload(projectId, "Autre", "%PDF-1.4 reason"u8.ToArray());

        var single = await Api.ClientFor(Seed.St).DeleteAsync($"/api/documents/{other}?reason=non");
        Assert.Equal(HttpStatusCode.BadRequest, single.StatusCode);
        Assert.Contains("REASON_REQUIRED", await single.Content.ReadAsStringAsync());
        var bulk = await Api.ClientFor(Seed.St).PostAsync("/api/documents/bulk",
            Json.Body(new { operation = "delete", documentIds = new[] { other }, force = true }));
        Assert.Equal(HttpStatusCode.BadRequest, bulk.StatusCode);
        Assert.True(Api.WithDb(db => db.Documents.Any(d => d.Id == other)));
    }

    [Fact]
    public async Task Bulk_delete_withdraws_too()
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), "bulk withdrawal");
        var other = await Upload(projectId, "Autre", "%PDF-1.4 autre"u8.ToArray());

        Assert.Equal(HttpStatusCode.OK, (await Api.ClientFor(Seed.St).PostAsync("/api/documents/bulk",
            Json.Body(new { operation = "delete", reason = "Pièces en double", documentIds = new[] { other }, force = true }))).StatusCode);

        var row = Api.WithDb(db => db.Documents.IgnoreQueryFilters().AsNoTracking().Single(d => d.Id == other));
        Assert.NotNull(row.WithdrawnAt);
        Assert.Equal(Seed.St, row.WithdrawnBy);
        Assert.True(File.Exists(row.Url.TrimStart('/')));
    }

    [Fact]
    public async Task The_backfill_dry_run_counts_the_files_not_in_place_and_writes_nothing()
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), "versions backfill dry run");
        var present = await Upload(projectId, "Rc", "%PDF-1.4 present"u8.ToArray());
        var absent = await Upload(projectId, "Cps", "%PDF-1.4 absent"u8.ToArray());
        // two documents from before versioning, one of whose files was not copied to the new server
        Api.WithDb(db => db.DocumentVersions.Where(v => v.DocumentId == present || v.DocumentId == absent).ExecuteDelete());
        var absentUrl = Api.WithDb(db => db.Documents.AsNoTracking().Single(d => d.Id == absent).Url);
        Api.WithDb(db => db.Documents.Where(d => d.Id == absent).ExecuteUpdate(s => s.SetProperty(d => d.Url, absentUrl + ".missing")));

        using var scope = Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var storage = scope.ServiceProvider.GetRequiredService<IFileStorageService>();
        var missing = await DocumentVersionBackfill.CountMissingFilesAsync(db, storage, NullLogger.Instance, versionsTableExists: true);

        Assert.Equal(1, missing);
        Assert.False(Api.WithDb(dbx => dbx.DocumentVersions.Any(v => v.DocumentId == present || v.DocumentId == absent)));
    }

    [Fact]
    public async Task The_backfill_gives_older_documents_one_hashed_version_and_runs_once()
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), "versions backfill");
        var bytes = "%PDF-1.4 before versioning"u8.ToArray();
        var rc = await Upload(projectId, "Rc", bytes);
        // as a document uploaded before 2026-11-16 and replaced once: no version row, FileVersion 2
        Api.WithDb(db =>
        {
            db.DocumentVersions.Where(v => v.DocumentId == rc).ExecuteDelete();
            return db.Documents.Where(d => d.Id == rc).ExecuteUpdate(s => s.SetProperty(d => d.FileVersion, 2));
        });

        using (var scope = Api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var storage = scope.ServiceProvider.GetRequiredService<IFileStorageService>();
            var outcome = await DocumentVersionBackfill.RunAsync(db, storage, NullLogger.Instance, dryRun: false);
            Assert.True(outcome.Rebuilt >= 1);
            Assert.True(outcome.EarlierVersionsLost >= 1);
            var again = await DocumentVersionBackfill.RunAsync(db, storage, NullLogger.Instance, dryRun: false);
            Assert.Equal(0, again.Rebuilt);
        }

        var version = Api.WithDb(db => db.DocumentVersions.AsNoTracking().Single(v => v.DocumentId == rc));
        Assert.True(version.Backfilled);
        Assert.Equal(2, version.Number);
        Assert.Equal(Sha(bytes), version.Sha256);

        // version 1 was never kept: the list says where it starts
        var data = (await Json.Read(await Api.ClientFor(Seed.St).GetAsync($"/api/documents/{rc}/versions")))["data"]!;
        Assert.Equal(2, data["earliestKept"]!.GetValue<int>());
    }
}
