using System.Net;
using Sigao.Api.Tests.Infrastructure;

namespace Sigao.Api.Tests;

[Collection(ApiCollection.Name)]
public class SmokeTests(ApiFixture fixture)
{
    [Fact]
    public async Task The_api_answers_and_rejects_anonymous_project_reads()
    {
        var anonymous = fixture.Factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/projects")).StatusCode);
        var admin = fixture.Factory.ClientFor(Seed.Admin);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/projects")).StatusCode);
    }
}
