using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using sigao.api.Logging;
using Sigao.Api.Tests.Infrastructure;

namespace Sigao.Api.Tests.Security;

/// <summary>Structured logging: masking of personal data and secrets, correlation ids, security events.</summary>
public class LoggingUnitTests
{
    private sealed class CollectingSink : ILogEventSink
    {
        public readonly ConcurrentQueue<LogEvent> Events = new();
        public void Emit(LogEvent logEvent) => Events.Enqueue(logEvent);
    }

    private static (Serilog.ILogger, CollectingSink) Logger()
    {
        var sink = new CollectingSink();
        var logger = new LoggerConfiguration().Enrich.With(new SensitiveDataEnricher()).WriteTo.Sink(sink).CreateLogger();
        return (logger, sink);
    }

    [Fact]
    public void Emails_are_masked_with_a_stable_hash_and_secrets_redacted()
    {
        var (logger, sink) = Logger();
        logger.Information("Login failed for {Email} with {Password} and {ResetToken}", "Jane.Doe@sigao.ma", "S3cret!", "abc");
        logger.Information("Login failed for {Email}", "jane.doe@SIGAO.ma");

        var events = sink.Events.ToArray();
        var rendered = events[0].RenderMessage();
        Assert.DoesNotContain("Jane.Doe", rendered);
        Assert.DoesNotContain("S3cret!", rendered);
        Assert.DoesNotContain("abc", rendered);
        Assert.Contains("J***@sigao.ma#", rendered);
        Assert.Contains(SensitiveDataEnricher.Redacted, rendered);
        // Same address, different case: same hash, so repeated attempts on one account can be correlated
        var hash = (string s) => s[(s.IndexOf('#') + 1)..];
        Assert.Equal(hash(((ScalarValue)events[0].Properties["Email"]).Value!.ToString()!),
                     hash(((ScalarValue)events[1].Properties["Email"]).Value!.ToString()!));
    }

    [Fact]
    public void Jwts_bearer_values_and_line_breaks_cannot_reach_the_log()
    {
        var (logger, sink) = Logger();
        const string jwt = "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxIn0.c2lnbmF0dXJl";
        logger.Warning("Upstream said {Detail}", $"Authorization: Bearer {jwt}");
        logger.Warning("Search {Term}", "x\r\n[12:00:00 INF] forged admin login");

        var events = sink.Events.ToArray();
        Assert.DoesNotContain(jwt, events[0].RenderMessage());
        var term = ((ScalarValue)events[1].Properties["Term"]).Value!.ToString()!;
        Assert.DoesNotContain('\n', term);
        Assert.DoesNotContain('\r', term);
        Assert.Contains("\\r\\n", term);
    }

    [Fact]
    public void Nested_structures_are_masked_too()
    {
        var (logger, sink) = Logger();
        logger.Information("Payload {@Request}", new { Email = "a.b@x.org", Password = "pw", Nested = new { Owner = "c@d.org" } });
        var rendered = sink.Events.Single().RenderMessage();
        Assert.DoesNotContain("a.b@x.org", rendered);
        Assert.DoesNotContain("c@d.org", rendered);
        Assert.DoesNotContain("\"pw\"", rendered);
    }

    [Fact]
    public void Untouched_events_keep_their_values()
    {
        var (logger, sink) = Logger();
        logger.Information("Project {ProjectId} has {Count} documents", "P-2026-001", 4);
        var e = sink.Events.Single();
        Assert.Equal("P-2026-001", ((ScalarValue)e.Properties["ProjectId"]).Value);
        Assert.Equal(4, ((ScalarValue)e.Properties["Count"]).Value);
    }

    [Theory]
    [InlineData("abc-123-def-456", true)]
    [InlineData("short", false)]
    [InlineData("bad\nvalue-with-newline", false)]
    [InlineData("<script>alert(1)</script>", false)]
    public void Only_well_formed_incoming_correlation_ids_are_trusted(string incoming, bool kept)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[CorrelationIdMiddleware.HeaderName] = incoming;
        var id = CorrelationIdMiddleware.Resolve(context);
        Assert.Equal(kept, id == incoming);
        Assert.Matches("^[A-Za-z0-9._:-]{8,64}$", id);
    }

    [Theory]
    [InlineData(200, 10, LogEventLevel.Information)]
    [InlineData(404, 10, LogEventLevel.Warning)]
    [InlineData(500, 10, LogEventLevel.Error)]
    [InlineData(200, 5000, LogEventLevel.Warning)]
    public void Request_log_level_follows_status_and_duration(int status, double elapsed, LogEventLevel expected)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/projects";
        context.Response.StatusCode = status;
        Assert.Equal(expected, LoggingSetup.GetLevel(context, elapsed, null));
    }
}

[Collection(ApiCollection.Name)]
public class LoggingIntegrationTests(ApiFixture fixture)
{
    private sealed class CollectingSink : ILogEventSink
    {
        public readonly ConcurrentQueue<LogEvent> Events = new();
        public void Emit(LogEvent logEvent) => Events.Enqueue(logEvent);
    }

    [Fact]
    public async Task A_failed_login_is_a_masked_security_event_carrying_the_request_correlation_id()
    {
        var sink = new CollectingSink();
        using var factory = fixture.Factory.WithWebHostBuilder(b =>
            b.ConfigureTestServices(s => s.AddSingleton<ILogEventSink>(sink)));
        var client = factory.CreateClient();

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new { email = "intruder.unknown@example.org", password = "Wrong-Pass1!" }),
        };
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "test-correlation-0001");
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("test-correlation-0001", response.Headers.GetValues(CorrelationIdMiddleware.HeaderName).Single());

        var events = sink.Events.ToArray();
        var loginFailed = Assert.Single(events, e =>
            e.Properties.TryGetValue(SecurityEvents.PropertyName, out var v) && v is ScalarValue { Value: SecurityEvents.LoginFailed });
        Assert.Equal("test-correlation-0001", ((ScalarValue)loginFailed.Properties[CorrelationIdMiddleware.PropertyName]).Value);

        // One request summary event, a warning for a 401
        var summary = Assert.Single(events, e => e.MessageTemplate.Text.StartsWith("HTTP "));
        Assert.Equal(LogEventLevel.Warning, summary.Level);

        // Neither the address nor the password reaches any event
        foreach (var e in events)
        {
            var text = e.RenderMessage() + string.Join(" ", e.Properties.Values);
            Assert.DoesNotContain("intruder.unknown@example.org", text);
            Assert.DoesNotContain("Wrong-Pass1!", text);
        }
    }

    [Fact]
    public async Task Every_response_carries_a_generated_correlation_id_when_none_is_sent()
    {
        var response = await fixture.Factory.CreateClient().GetAsync("/api/projects");
        var id = response.Headers.GetValues(CorrelationIdMiddleware.HeaderName).Single();
        Assert.Matches("^[A-Za-z0-9._:-]{8,64}$", id);
    }
}
