using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using sigao.api.Consultation;
using sigao.api.Models;
using Sigao.Api.Tests.Infrastructure;

namespace Sigao.Api.Tests.Consultation;

/// <summary>
/// The consultation end to end: a participant's submission (multipart, files, double sends), what they may see, what
/// reviewers may do (permission read from the database), the review's concurrency check and the audit journal.
/// </summary>
[Collection(ApiCollection.Name)]
public class ConsultationApiTests(ApiFixture fixture)
{
    private ApiFactory Api => fixture.Factory;

    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52];

    public static MultipartFormDataContent Form(object payload, params (int Item, string Name, byte[] Bytes)[] files)
    {
        var form = new MultipartFormDataContent { { new StringContent(JsonSerializer.Serialize(payload, Json.Web)), "payload" } };
        foreach (var (item, name, bytes) in files)
        {
            var content = new ByteArrayContent(bytes);
            content.Headers.ContentType = new MediaTypeHeaderValue(name.EndsWith(".pdf", StringComparison.Ordinal) ? "application/pdf" : "image/png");
            form.Add(content, $"item-{item}", name);
        }
        return form;
    }

    private static object Payload(string? key = null, Dictionary<string, List<string>?>? answers = null, List<ConsultationItemInput>? items = null) => new
    {
        submissionKey = key ?? Guid.NewGuid().ToString(),
        answers = answers ?? ConsultationValidatorTests.SmAnswers(),
        items = items ?? [ConsultationValidatorTests.Item()],
    };

    private async Task<JsonObject> SubmitOk(string user, object? payload = null, params (int, string, byte[])[] files)
    {
        var response = await Api.ClientFor(user).PostAsync("/api/consultation/submissions", Form(payload ?? Payload(), files));
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Created, body);
        return JsonNode.Parse(body)!.AsObject();
    }

    private string Reviewer()
    {
        const string id = "user-fa-consultation";
        Api.WithDb(db =>
        {
            if (!db.Users.Any(u => u.Id == id))
            {
                db.Users.Add(new User { Id = id, FullName = "Admin fonctionnel", Email = $"{id}@sigao.test", PasswordHash = "x", Role = "FunctionalAdmin", IsActive = true });
                db.SaveChanges();
            }
            return 0;
        });
        return id;
    }

    private int AuditCount(string operation, string resourceId) =>
        Api.WithDb(db => db.AuditLogs.Count(a => a.Operation == operation && a.ResourceId == resourceId && a.Category == "Consultation"));

    [Fact]
    public async Task The_questionnaire_is_served_with_the_service_of_the_callers_role()
    {
        var q = JsonNode.Parse(await Api.ClientFor(Seed.Sb).GetStringAsync("/api/consultation/questionnaire"))!;
        Assert.Equal("SB", (string)q["defaultService"]!);
        Assert.True((bool)q["open"]!);
        Assert.False((bool)q["canReview"]!);
        Assert.Equal(Questionnaire.Questions.Count, q["questions"]!.AsArray().Count);
        Assert.Equal("Votre profil", (string)q["steps"]![0]!["title"]!);

        var admin = JsonNode.Parse(await Api.ClientFor(Seed.Admin).GetStringAsync("/api/consultation/questionnaire"))!;
        Assert.Equal("AUTRE", (string)admin["defaultService"]!);
        Assert.True((bool)admin["canReview"]!);
    }

    [Fact]
    public async Task A_submission_is_saved_with_its_points_answers_and_files_and_journaled()
    {
        var created = await SubmitOk(Seed.Sm, null, (0, "capture.png", Png));
        var reference = (string)created["reference"]!;
        Assert.Matches(@"^CONS-\d{4}-\d{4}$", reference);
        Assert.Equal(1, (int)created["itemCount"]!);
        Assert.Equal(1, (int)created["attachmentCount"]!);

        var id = (string)created["id"]!;
        var saved = Api.WithDb(db => db.FeedbackSubmissions.Where(s => s.Id == id)
            .Select(s => new { s.Service, s.Function, s.MayContact, s.UserName, Answers = s.Answers.Count, Items = s.Items.Count }).Single());
        Assert.Equal("SM", saved.Service);
        Assert.Equal("Chef du service des marchés", saved.Function);
        Assert.True(saved.MayContact);
        Assert.Equal("SM user-sm", saved.UserName);
        Assert.Equal(1, saved.Items);
        Assert.Equal(ConsultationValidatorTests.SmAnswers().Count - 3, saved.Answers); // service, function, mayContact are columns
        Assert.Equal(1, AuditCount(ConsultationAuditOperations.Submit, id));

        var mine = JsonNode.Parse(await Api.ClientFor(Seed.Sm).GetStringAsync("/api/consultation/submissions/mine"))!.AsArray();
        var own = mine.Single(s => (string)s!["id"]! == id)!;
        Assert.Equal("NOUVEAU", (string)own["items"]![0]!["status"]!);
        Assert.Equal($"{reference}-1", (string)own["items"]![0]!["reference"]!);

        // somebody else's contributions are not in my list
        var others = JsonNode.Parse(await Api.ClientFor(Seed.St).GetStringAsync("/api/consultation/submissions/mine"))!.AsArray();
        Assert.DoesNotContain(others, s => (string)s!["id"]! == id);
    }

    [Fact]
    public async Task Sending_the_same_key_twice_saves_one_submission()
    {
        var key = Guid.NewGuid().ToString();
        var first = await SubmitOk(Seed.Ce, Payload(key, CeAnswers()));

        var again = await Api.ClientFor(Seed.Ce).PostAsync("/api/consultation/submissions", Form(Payload(key, CeAnswers())));
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        var body = JsonNode.Parse(await again.Content.ReadAsStringAsync())!;
        Assert.True((bool)body["alreadyReceived"]!);
        Assert.Equal((string)first["reference"]!, (string)body["reference"]!);
        Assert.Equal(1, Api.WithDb(db => db.FeedbackSubmissions.Count(s => s.SubmissionKey == key)));

        // another person's key is not theirs to reuse
        var stolen = await Api.ClientFor(Seed.Sb).PostAsync("/api/consultation/submissions", Form(Payload(key)));
        Assert.Equal(HttpStatusCode.Conflict, stolen.StatusCode);
    }

    private static Dictionary<string, List<string>?> CeAnswers()
    {
        var a = ConsultationValidatorTests.SmAnswers();
        a["profil.service"] = ["CE"];
        a["circuit.ce"] = ["NON"];
        a["circuit.serviceDetail"] = ["Ajouter le motif « pièce non conforme »."];
        foreach (var k in new[] { "circuit.sm", "informations.visaThreshold", "informations.openingDelay", "suivi.contractingSteps", "suivi.priority" }) a.Remove(k);
        return a;
    }

    [Fact]
    public async Task An_invalid_submission_is_refused_field_by_field_and_nothing_is_saved()
    {
        var answers = ConsultationValidatorTests.SmAnswers();
        answers.Remove("profil.function");
        var key = Guid.NewGuid().ToString();
        var response = await Api.ClientFor(Seed.Sm).PostAsync("/api/consultation/submissions", Form(Payload(key, answers)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        Assert.Equal("VALIDATION_ERROR", (string)body["error"]!["code"]!);
        Assert.Equal("Répondez à cette question.", (string)body["errors"]!["answers.profil.function"]![0]!);
        Assert.Equal(0, Api.WithDb(db => db.FeedbackSubmissions.Count(s => s.SubmissionKey == key)));

        // no key, no JSON
        var noKey = await Api.ClientFor(Seed.Sm).PostAsync("/api/consultation/submissions", Form(new { answers = ConsultationValidatorTests.SmAnswers() }));
        Assert.Equal(HttpStatusCode.BadRequest, noKey.StatusCode);
        var garbage = new MultipartFormDataContent { { new StringContent("{not json"), "payload" } };
        Assert.Equal(HttpStatusCode.BadRequest, (await Api.ClientFor(Seed.Sm).PostAsync("/api/consultation/submissions", garbage)).StatusCode);
    }

    [Theory]
    [InlineData("script.exe", "seuls les fichiers PNG, JPG et PDF")]
    [InlineData("faux.png", "ne correspond pas à son extension")]
    public async Task Files_other_than_real_images_and_PDF_are_refused(string name, string message)
    {
        var bytes = "MZ this is not an image"u8.ToArray();
        var key = Guid.NewGuid().ToString();
        var response = await Api.ClientFor(Seed.Sm).PostAsync("/api/consultation/submissions", Form(Payload(key), (0, name, bytes)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        Assert.Contains(message, (string)body["errors"]!["items[0].attachments"]![0]!, StringComparison.Ordinal);
        Assert.Equal(0, Api.WithDb(db => db.FeedbackSubmissions.Count(s => s.SubmissionKey == key)));
    }

    [Fact]
    public async Task Too_many_files_on_a_point_or_a_file_for_no_point_are_refused()
    {
        var four = Enumerable.Range(0, 4).Select(i => (0, $"c{i}.png", Png)).ToArray();
        var response = await Api.ClientFor(Seed.Sm).PostAsync("/api/consultation/submissions", Form(Payload(), four));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var orphan = await Api.ClientFor(Seed.Sm).PostAsync("/api/consultation/submissions", Form(Payload(), (5, "c.png", Png)));
        Assert.Equal(HttpStatusCode.BadRequest, orphan.StatusCode);
    }

    [Fact]
    public async Task Only_reviewers_see_the_submissions_and_the_permission_is_read_from_the_database()
    {
        foreach (var path in new[] { "items", "items/summary", "export", "rules" })
            Assert.Equal(HttpStatusCode.Forbidden, (await Api.ClientFor(Seed.Sm).GetAsync($"/api/consultation/{path}")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await Api.ClientFor(Reviewer()).GetAsync("/api/consultation/items")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Api.ClientFor(Seed.Admin).GetAsync("/api/consultation/items")).StatusCode);

        // granted to one user: works at once, without a new token
        Api.WithDb(db =>
        {
            db.UserPermissions.Add(new UserPermission { UserId = Seed.Tp, Permission = Permissions.ReviewFeedback, IsGranted = true });
            return db.SaveChanges();
        });
        try
        {
            Assert.Equal(HttpStatusCode.OK, (await Api.ClientFor(Seed.Tp).GetAsync("/api/consultation/items")).StatusCode);
        }
        finally
        {
            Api.WithDb(db =>
            {
                db.UserPermissions.RemoveRange(db.UserPermissions.Where(p => p.UserId == Seed.Tp && p.Permission == Permissions.ReviewFeedback));
                return db.SaveChanges();
            });
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await Api.ClientFor(Seed.Tp).GetAsync("/api/consultation/items")).StatusCode);

        // deleting is the administrator's alone
        Assert.Equal(HttpStatusCode.Forbidden, (await Api.ClientFor(Reviewer()).DeleteAsync("/api/consultation/submissions/x")).StatusCode);
    }

    [Fact]
    public async Task An_attachment_is_downloaded_by_its_author_or_a_reviewer_only()
    {
        var created = await SubmitOk(Seed.Sm, null, (0, "capture.png", Png));
        var attachmentId = Api.WithDb(db => db.FeedbackAttachments.Where(a => a.Item!.SubmissionId == (string)created["id"]!).Select(a => a.Id).Single());
        var url = $"/api/consultation/attachments/{attachmentId}";

        var mine = await Api.ClientFor(Seed.Sm).GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, mine.StatusCode);
        Assert.Equal(Png, await mine.Content.ReadAsByteArrayAsync());
        Assert.Equal("attachment", mine.Content.Headers.ContentDisposition!.DispositionType);
        Assert.Equal("nosniff", mine.Headers.GetValues("X-Content-Type-Options").Single());

        Assert.Equal(HttpStatusCode.NotFound, (await Api.ClientFor(Seed.Sb).GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Api.ClientFor(Reviewer()).GetAsync(url)).StatusCode);
        Assert.Equal(1, AuditCount(ConsultationAuditOperations.AttachmentDownload, attachmentId));
    }

    [Fact]
    public async Task A_review_qualifies_a_point_refuses_a_stale_copy_and_is_journaled()
    {
        var created = await SubmitOk(Seed.St, Payload(answers: StAnswers()));
        var reviewer = Api.ClientFor(Reviewer());
        var list = JsonNode.Parse(await reviewer.GetStringAsync($"/api/consultation/items?search={created["reference"]}"))!;
        Assert.Equal(1, (int)list["total"]!);
        var item = list["items"]![0]!;
        var id = (string)item["id"]!;
        var version = (string)item["rowVersion"]!;

        var ok = await reviewer.PatchAsync($"/api/consultation/items/{id}", Json.Body(new
        {
            status = "RETENU", reviewPriority = "BLOQUANT", requirementRef = "EX-012", publicNote = "Retenu pour la mise en production.", rowVersion = version,
        }));
        var reviewed = JsonNode.Parse(await ok.Content.ReadAsStringAsync())!;
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal("RETENU", (string)reviewed["status"]!);
        Assert.Equal("BLOQUANT", (string)reviewed["reviewPriority"]!);
        Assert.Equal("IMPORTANT", (string)reviewed["priority"]!); // the participant's own choice stays
        Assert.Equal("Admin fonctionnel", (string)reviewed["reviewedByName"]!);
        Assert.NotEqual(version, (string)reviewed["rowVersion"]!);

        // the copy read before the change is refused
        var stale = await reviewer.PatchAsync($"/api/consultation/items/{id}", Json.Body(new { status = "TRAITE", rowVersion = version }));
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        // a duplicate must say of which point
        var noTarget = await reviewer.PatchAsync($"/api/consultation/items/{id}", Json.Body(new { status = "DOUBLON", rowVersion = (string)reviewed["rowVersion"]! }));
        Assert.Equal(HttpStatusCode.BadRequest, noTarget.StatusCode);

        var journal = Api.WithDb(db => db.AuditLogs.Single(a => a.Operation == ConsultationAuditOperations.Review && a.ResourceId == id));
        Assert.Contains("\"status\":{\"before\":\"NOUVEAU\",\"after\":\"RETENU\"}", journal.Metadata, StringComparison.Ordinal);

        // the participant sees the outcome and the public note, not the internal one
        var mine = JsonNode.Parse(await Api.ClientFor(Seed.St).GetStringAsync("/api/consultation/submissions/mine"))!.AsArray();
        var own = mine.SelectMany(s => s!["items"]!.AsArray()).Single(i => (string)i!["id"]! == id)!;
        Assert.Equal("RETENU", (string)own["status"]!);
        Assert.Equal("Retenu pour la mise en production.", (string)own["publicNote"]!);
        Assert.Null(own["reviewNote"]);
    }

    private static Dictionary<string, List<string>?> StAnswers()
    {
        var a = ConsultationValidatorTests.SmAnswers();
        a["profil.service"] = ["ST"];
        a["circuit.st"] = ["OUI"];
        foreach (var k in new[] { "circuit.sm", "informations.visaThreshold", "informations.openingDelay" }) a.Remove(k);
        return a;
    }

    [Fact]
    public async Task Filters_summary_export_and_rules_answer_reviewers()
    {
        await SubmitOk(Seed.Sb, Payload(answers: SbAnswers()));
        var reviewer = Api.ClientFor(Reviewer());

        var sb = JsonNode.Parse(await reviewer.GetStringAsync("/api/consultation/items?service=SB&pageSize=100"))!;
        Assert.True((int)sb["total"]! >= 1);
        Assert.All(sb["items"]!.AsArray(), i => Assert.Equal("SB", (string)i!["service"]!));

        var summary = JsonNode.Parse(await reviewer.GetStringAsync("/api/consultation/items/summary"))!;
        Assert.True((int)summary["byService"]!["SB"]! >= 1);

        var export = JsonNode.Parse(await reviewer.GetStringAsync("/api/consultation/export?service=SB"))!;
        Assert.NotEmpty(export["items"]!.AsArray());
        Assert.NotEmpty(export["submissions"]!.AsArray());
        Assert.True(Api.WithDb(db => db.AuditLogs.Any(a => a.Operation == ConsultationAuditOperations.Export)));

        var rules = JsonNode.Parse(await reviewer.GetStringAsync("/api/consultation/rules"))!.AsArray();
        var visa = rules.Single(r => (string)r!["key"]! == "informations.visaThreshold")!;
        Assert.True((int)visa["counts"]!["AUTRE"]!["SB"]! >= 1);
        Assert.Contains(visa["texts"]!.AsArray(), t => (string)t!["value"]! == "3 000 000");
        var normal = rules.Single(r => (string)r!["key"]! == "delais.normalDays")!;
        Assert.Contains(7, normal["numbers"]!["SB"]!.AsArray().Select(n => (int)n!));
    }

    private static Dictionary<string, List<string>?> SbAnswers()
    {
        var a = ConsultationValidatorTests.SmAnswers();
        a["profil.service"] = ["SB"];
        a["circuit.sb"] = ["OUI"];
        a["informations.visaThreshold"] = ["AUTRE"];
        a["informations.visaThresholdOther"] = ["3 000 000"];
        a["delais.normalDays"] = ["7"];
        a["delais.lateDays"] = ["15"];
        foreach (var k in new[] { "circuit.sm", "informations.openingDelay", "suivi.contractingSteps", "suivi.priority", "delais.returnClock" }) a.Remove(k);
        return a;
    }

    [Fact]
    public async Task The_administrator_deletes_a_submission_with_its_files()
    {
        var created = await SubmitOk(Seed.Tp, Payload(answers: TpAnswers()), (0, "capture.png", Png));
        var id = (string)created["id"]!;
        Assert.Equal(HttpStatusCode.NoContent, (await Api.ClientFor(Seed.Admin).DeleteAsync($"/api/consultation/submissions/{id}")).StatusCode);
        Assert.False(Api.WithDb(db => db.FeedbackSubmissions.Any(s => s.Id == id)));
        Assert.False(Api.WithDb(db => db.FeedbackAttachments.Any(a => a.Item!.SubmissionId == id)));
        Assert.Equal(1, AuditCount(ConsultationAuditOperations.Delete, id));
    }

    private static Dictionary<string, List<string>?> TpAnswers()
    {
        var a = ConsultationValidatorTests.SmAnswers();
        a["profil.service"] = ["TP"];
        a["circuit.paymentView"] = ["OUI"];
        foreach (var k in new[] { "circuit.match", "circuit.sm", "informations.visaThreshold", "informations.openingDelay", "suivi.contractingSteps", "suivi.priority",
                     "delais.normalDays", "delais.lateDays", "delais.returnClock" }) a.Remove(k);
        return a;
    }

    /// <summary>The same API and database with other settings (closing date, hourly limit), signed in with the run's tokens.</summary>
    private HttpClient ClientWith(string user, string key, string value)
    {
        var factory = Api.WithWebHostBuilder(b => b.UseSetting(key, value));
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Authorization = Api.ClientFor(user).DefaultRequestHeaders.Authorization;
        return client;
    }

    [Fact]
    public async Task A_closed_consultation_refuses_contributions_and_says_so()
    {
        var client = ClientWith(Seed.Sm, "Consultation:ClosesAt", "2020-01-31");
        var questionnaire = JsonNode.Parse(await client.GetStringAsync("/api/consultation/questionnaire"))!;
        Assert.False((bool)questionnaire["open"]!);

        var response = await client.PostAsync("/api/consultation/submissions", Form(Payload()));
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("CONSULTATION_CLOSED", (string)JsonNode.Parse(await response.Content.ReadAsStringAsync())!["error"]!["code"]!);
    }

    [Fact]
    public async Task A_person_cannot_send_more_than_the_hourly_limit()
    {
        const string user = "user-consultation-limit";
        Api.WithDb(db =>
        {
            if (!db.Users.Any(u => u.Id == user))
                db.Users.Add(new User { Id = user, FullName = "Limite", Email = $"{user}@sigao.test", PasswordHash = "x", Role = "SM", IsActive = true });
            return db.SaveChanges();
        });
        var client = ClientWith(user, "Consultation:SubmissionsPerHour", "2");
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsync("/api/consultation/submissions", Form(Payload()))).StatusCode);
        var key = Guid.NewGuid().ToString();
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsync("/api/consultation/submissions", Form(Payload(key)))).StatusCode);

        Assert.Equal((HttpStatusCode)429, (await client.PostAsync("/api/consultation/submissions", Form(Payload()))).StatusCode);
        // a resend of a key already received is still answered (the page retrying after a lost answer)
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync("/api/consultation/submissions", Form(Payload(key)))).StatusCode);
    }
}
