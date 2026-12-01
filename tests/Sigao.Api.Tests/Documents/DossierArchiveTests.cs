using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using sigao.api.Data;
using sigao.api.Services;
using Sigao.Api.Tests.Infrastructure;
using Sigao.Api.Tests.Projects;

namespace Sigao.Api.Tests.Documents;

/// <summary>
/// The dossier archive (document versions, step 4): frozen in the same transaction as the move that ends
/// contractualisation, then read-only for everyone, never deleted, with a manifest whose SHA-256 and files can be
/// checked later. Here an administrator closes the dossier (« appel infructueux »), the shortest way past contractualisation.
/// </summary>
[Collection(DossierV2Collection.Name)]
public class DossierArchiveTests(DossierV2Fixture fixture)
{
    private ApiFactory Api => fixture.Factory;

    private static ByteArrayContent Pdf(byte[] bytes)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        return file;
    }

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

    private async Task<HttpResponseMessage> Close(string projectId)
    {
        var body = await ProjectApi.Full(Api.ClientFor(Seed.Admin), projectId);
        body["dao"]!["stage"] = "CLOSED";
        body["history"] = new JsonArray();
        return await Api.ClientFor(Seed.Admin).PatchAsync($"/api/projects/{projectId}", Json.Body(body));
    }

    /// <summary>A dossier with a CPS replaced once and a withdrawn avis, then closed (archived).</summary>
    private async Task<(string ProjectId, string Cps, string Avis)> Archived(string title)
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), title);
        var cps = await Upload(projectId, "Cps", "%PDF-1.4 cps v1"u8.ToArray());
        Assert.Equal(HttpStatusCode.OK, (await Api.ClientFor(Seed.St).PutAsync($"/api/documents/{cps}/replace-file",
            new MultipartFormDataContent { { Pdf("%PDF-1.4 cps v2"u8.ToArray()), "File", "cps.pdf" } })).StatusCode);
        var avis = await Upload(projectId, "AvisDeLAppelDOffre", "%PDF-1.4 avis"u8.ToArray());
        Assert.Equal(HttpStatusCode.OK, (await Api.ClientFor(Seed.St).DeleteAsync($"/api/documents/{avis}?reason=Avis%20erron%C3%A9")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Close(projectId)).StatusCode);
        return (projectId, cps, avis);
    }

    private static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    [Fact]
    public async Task Closing_the_dossier_freezes_a_manifest_of_every_version_and_withdrawal()
    {
        var (projectId, cps, avis) = await Archived("archive manifest");

        var view = (await Json.Read(await Api.ClientFor(Seed.Ce).GetAsync($"/api/archive/{projectId}")))["data"]!;
        Assert.True(view["archived"]!.GetValue<bool>());
        Assert.Equal("CLOSED", view["frozenToStage"]!.GetValue<string>());
        Assert.Equal("appel_infructueux", view["retentionCategory"]!.GetValue<string>());

        var documents = view["manifest"]!["documents"]!.AsArray();
        var cpsEntry = documents.Single(d => d!["id"]!.GetValue<string>() == cps)!;
        Assert.Equal([Sha("%PDF-1.4 cps v1"u8.ToArray()), Sha("%PDF-1.4 cps v2"u8.ToArray())],
            cpsEntry["versions"]!.AsArray().Select(v => v!["sha256"]!.GetValue<string>()));
        var avisEntry = documents.Single(d => d!["id"]!.GetValue<string>() == avis)!;
        Assert.Equal("Avis erroné", avisEntry["withdrawn"]!["reason"]!.GetValue<string>());
        Assert.Contains(view["manifest"]!["stageMoves"]!.AsArray(), m => m!["to"]!.GetValue<string>() == "CLOSED");

        // the file is the stored manifest, byte for byte
        var file = await Api.ClientFor(Seed.Ce).GetAsync($"/api/archive/{projectId}/manifest");
        Assert.Equal(HttpStatusCode.OK, file.StatusCode);
        Assert.Equal(view["manifestSha256"]!.GetValue<string>(), Sha(await file.Content.ReadAsByteArrayAsync()));

        var check = (await Json.Read(await Api.ClientFor(Seed.Ce).GetAsync($"/api/archive/{projectId}/verify")))["data"]!;
        Assert.True(check["intact"]!.GetValue<bool>());
        Assert.Equal(3, check["files"]!.AsArray().Count);

        // the withdrawn avis is still readable from the archive
        var withdrawn = await Api.ClientFor(Seed.Ce).GetAsync($"/api/archive/{projectId}/documents/{avis}/versions/1/download");
        Assert.Equal(HttpStatusCode.OK, withdrawn.StatusCode);
        Assert.Equal("%PDF-1.4 avis"u8.ToArray(), await withdrawn.Content.ReadAsByteArrayAsync());
        Assert.Equal(HttpStatusCode.Forbidden, (await Api.ClientFor(Seed.OtherSt).GetAsync($"/api/archive/{projectId}")).StatusCode);
    }

    [Fact]
    public async Task An_archived_dossier_is_read_only_for_everyone_and_never_deleted()
    {
        var (projectId, cps, _) = await Archived("archive frozen");

        foreach (var user in new[] { Seed.St, Seed.Admin })
        {
            var replace = await Api.ClientFor(user).PutAsync($"/api/documents/{cps}/replace-file",
                new MultipartFormDataContent { { Pdf("%PDF-1.4 late"u8.ToArray()), "File", "cps.pdf" } });
            Assert.Equal(HttpStatusCode.Forbidden, replace.StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await Api.ClientFor(user).DeleteAsync($"/api/documents/{cps}?reason=Trop%20tard")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await Api.ClientFor(user).PatchAsync($"/api/documents/{cps}", Json.Body(new { name = "x.pdf" }))).StatusCode);
        }
        var upload = await Api.ClientFor(Seed.St).PostAsync("/api/documents/upload", new MultipartFormDataContent
        {
            { Pdf("%PDF-1.4 late"u8.ToArray()), "File", "late.pdf" },
            { new StringContent("late.pdf"), "Name" },
            { new StringContent("Autre"), "Category" },
            { new StringContent(projectId), "DaoId" },
        });
        Assert.Equal(HttpStatusCode.Forbidden, upload.StatusCode);

        var delete = await Api.ClientFor(Seed.Admin).DeleteAsync($"/api/projects/{projectId}");
        Assert.Equal(HttpStatusCode.Conflict, delete.StatusCode);
        Assert.Equal(2, Api.WithDb(db => db.Documents.AsNoTracking().Single(d => d.Id == cps).FileVersion));
    }

    [Fact]
    public async Task The_check_finds_a_file_changed_on_disk()
    {
        var (projectId, cps, _) = await Archived("archive tamper");
        var path = Api.WithDb(db => db.DocumentVersions.AsNoTracking().Single(v => v.DocumentId == cps && v.Number == 1).StoragePath);
        await File.WriteAllBytesAsync(path.TrimStart('/'), "%PDF-1.4 altered"u8.ToArray());

        var check = (await Json.Read(await Api.ClientFor(Seed.St).GetAsync($"/api/archive/{projectId}/verify")))["data"]!;
        Assert.False(check["intact"]!.GetValue<bool>());
        Assert.True(check["manifestIntact"]!.GetValue<bool>());
        Assert.Equal("mismatch", check["files"]!.AsArray()
            .Single(f => f!["documentId"]!.GetValue<string>() == cps && f["version"]!.GetValue<int>() == 1)!["status"]!.GetValue<string>());
    }

    [Fact]
    public async Task Only_an_administrator_sets_a_legal_hold_with_a_reason()
    {
        var (projectId, _, _) = await Archived("archive hold");
        object Hold(string? reason) => new { hold = true, reason };

        Assert.Equal(HttpStatusCode.Forbidden, (await Api.ClientFor(Seed.Sm).PutAsync($"/api/archive/{projectId}/legal-hold", Json.Body(Hold("Contentieux en cours")))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Api.ClientFor(Seed.Admin).PutAsync($"/api/archive/{projectId}/legal-hold", Json.Body(Hold("")))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Api.ClientFor(Seed.Admin).PutAsync($"/api/archive/{projectId}/legal-hold", Json.Body(Hold("Contentieux en cours")))).StatusCode);
        var view = (await Json.Read(await Api.ClientFor(Seed.St).GetAsync($"/api/archive/{projectId}")))["data"]!;
        Assert.True(view["legalHold"]!.GetValue<bool>());

        var open = await ProjectApi.Create(Api.ClientFor(Seed.St), "archive hold not archived");
        Assert.Equal(HttpStatusCode.NotFound, (await Api.ClientFor(Seed.Admin).PutAsync($"/api/archive/{open}/legal-hold", Json.Body(Hold("Contentieux en cours")))).StatusCode);
        var preview = (await Json.Read(await Api.ClientFor(Seed.St).GetAsync($"/api/archive/{open}")))["data"]!;
        Assert.False(preview["archived"]!.GetValue<bool>());
    }

    [Fact]
    public async Task The_backfill_archives_dossiers_closed_before_archiving_existed()
    {
        var (projectId, _, _) = await Archived("archive backfill");
        Api.WithDb(db => db.DossierArchives.Where(a => a.ProjectId == projectId).ExecuteDelete());

        using var scope = Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var archive = scope.ServiceProvider.GetRequiredService<IDossierArchiveService>();
        Assert.True(await DossierArchiveBackfill.RunAsync(db, archive, NullLogger.Instance, dryRun: false) >= 1);
        Assert.Equal(0, await DossierArchiveBackfill.RunAsync(db, archive, NullLogger.Instance, dryRun: false));
        var record = Api.WithDb(d => d.DossierArchives.AsNoTracking().Single(a => a.ProjectId == projectId));
        Assert.True(record.Backfilled);
        Assert.Equal("CLOSED", record.FrozenToStage);
    }
}
