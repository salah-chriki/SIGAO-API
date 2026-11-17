using System.IO.Compression;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using Sigao.Api.Tests.Infrastructure;

namespace Sigao.Api.Tests.Security;

/// <summary>Response compression (Program.cs): JSON lists are compressed when the client asks; /api/auth never is (BREACH).</summary>
[Collection(ApiCollection.Name)]
public class CompressionTests(ApiFixture fixture)
{
    private static HttpRequestMessage Get(string path, string encoding)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue(encoding));
        return request;
    }

    [Theory]
    [InlineData("br")]
    [InlineData("gzip")]
    public async Task Json_lists_are_compressed_and_decode_to_the_same_body(string encoding)
    {
        var client = fixture.Factory.ClientFor(Seed.Admin);
        var plain = await client.GetStringAsync("/api/projects/dashboard-projects");

        var response = await client.SendAsync(Get("/api/projects/dashboard-projects", encoding));
        response.EnsureSuccessStatusCode();
        Assert.Equal(encoding, Assert.Single(response.Content.Headers.ContentEncoding));
        Assert.Contains("Accept-Encoding", response.Headers.Vary);

        await using var raw = await response.Content.ReadAsStreamAsync();
        await using Stream decoded = encoding == "br" ? new BrotliStream(raw, CompressionMode.Decompress) : new GZipStream(raw, CompressionMode.Decompress);
        var body = await new StreamReader(decoded).ReadToEndAsync();
        Assert.Equal(JsonNode.Parse(plain)!.ToJsonString(), JsonNode.Parse(body)!.ToJsonString());
    }

    [Fact]
    public async Task A_browser_accepting_both_gets_gzip_which_is_smaller_at_the_fastest_level()
    {
        var client = fixture.Factory.ClientFor(Seed.Admin);
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/projects/dashboard-projects");
        foreach (var encoding in new[] { "gzip", "deflate", "br", "zstd" }) // Chrome's header
            request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue(encoding));
        var response = await client.SendAsync(request);
        Assert.Equal("gzip", Assert.Single(response.Content.Headers.ContentEncoding));
    }

    [Fact]
    public async Task Auth_responses_are_never_compressed()
    {
        var client = fixture.Factory.ClientFor(Seed.Admin);
        var response = await client.SendAsync(Get("/api/auth/validate", "gzip"));
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}");
        Assert.Empty(response.Content.Headers.ContentEncoding);
    }
}
