using System.Globalization;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Sigao.Api.Tests.Infrastructure;

/// <summary>
/// Turns API responses into stable, readable snapshots. Generated GUIDs become id_1, id_2… in order of first
/// appearance (so references between objects stay visible); server timestamps within a day of the API's pinned
/// clock (ApiFactory.Clock), or real timestamps written during the run (entity defaults still read the machine
/// clock), become &lt;now&gt;. Seed ids and dates the test sent are kept as they are.
/// </summary>
public sealed partial class Snapshot
{
    private readonly Dictionary<string, string> _ids = new();
    private readonly DateTime _runStart = DateTime.UtcNow;
    private readonly DateTime _clockStart = ApiFactory.Clock.GetUtcNow().UtcDateTime;

    [GeneratedRegex("^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$")]
    private static partial Regex Guid();

    [GeneratedRegex(@"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}")]
    private static partial Regex InlineGuid();

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}")]
    private static partial Regex Timestamp();

    // random parts of stored files and error messages: the per-run upload folder, the `_<unix time>_<8 hex>` file
    // name suffix, and the 8-hex transaction id quoted in create-with-documents errors
    [GeneratedRegex(@"run-[0-9a-f]{32}")]
    private static partial Regex RunFolder();
    [GeneratedRegex(@"_\d{10}_[0-9a-f]{8}\.")]
    private static partial Regex FileSuffix();
    [GeneratedRegex(@"Transaction [0-9a-f]{8}")]
    private static partial Regex TransactionId();

    public string Id(string raw) => _ids.TryGetValue(raw, out var id) ? id : _ids[raw] = $"id_{_ids.Count + 1}";

    /// <summary>
    /// Orders that the API does not guarantee are made canonical before ids are numbered: lots come back in
    /// GUID order from the split lot query (BUGS-FOUND B16), and projects created in the same instant tie on
    /// CreatedAt. Lots sort by lotNumber, bids by company, projects by name then direction. traceId is random per request.
    /// </summary>
    public static JsonNode? Canonicalize(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject o:
                return new JsonObject(o.Select(kv => KeyValuePair.Create(kv.Key,
                    kv.Key == "traceId" ? JsonValue.Create("<trace>")
                    : kv.Key == "rowVersion" && kv.Value is not null ? JsonValue.Create("<version>") : Canonicalize(kv.Value))));
            case JsonArray a:
                var items = a.Select(Canonicalize).ToList();
                string? key(JsonNode? n, string k) => n is JsonObject o && o[k] is JsonValue v ? v.ToString() : null;
                if (items.Count > 1 && items.All(i => key(i, "lotNumber") != null))
                    items = items.OrderBy(i => key(i, "lotNumber"), StringComparer.Ordinal).ToList();
                else if (items.Count > 1 && items.All(i => key(i, "companyName") != null))
                    items = items.OrderBy(i => key(i, "companyName"), StringComparer.Ordinal).ToList();
                else if (items.Count > 1 && items.All(i => key(i, "initiatorId") != null && key(i, "directionId") != null))
                    items = items.OrderBy(i => key(i, "name"), StringComparer.Ordinal).ThenBy(i => key(i, "directionId"), StringComparer.Ordinal).ToList();
                return new JsonArray(items.ToArray());
            default:
                return node?.DeepClone();
        }
    }

    public JsonNode? Normalize(JsonNode? node) => node switch
    {
        JsonObject o => new JsonObject(o.Select(kv => KeyValuePair.Create(kv.Key, Normalize(kv.Value)))),
        JsonArray a => new JsonArray(a.Select(Normalize).ToArray()),
        JsonValue v when v.TryGetValue(out string? s) => JsonValue.Create(NormalizeString(s)),
        JsonValue v => v.DeepClone(),
        _ => null,
    };

    private string NormalizeString(string s)
    {
        if (Guid().IsMatch(s)) return Id(s.ToLowerInvariant());
        if (Timestamp().IsMatch(s) && DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var t)
            && (Math.Abs((t - _clockStart).TotalHours) < 24
                // a machine-clock stamp has a time of day; a computed date (a threshold, an opening) is a bare day
                || (Math.Abs((t - _runStart).TotalHours) < 24 && t.TimeOfDay != TimeSpan.Zero)))
            return "<now>";
        s = RunFolder().Replace(s, "<run>");
        s = FileSuffix().Replace(s, "_<ts>_<rand>.");
        s = TransactionId().Replace(s, "Transaction <id>");
        return InlineGuid().Replace(s, m => Id(m.Value.ToLowerInvariant()));
    }

    /// <summary>
    /// Status and normalized JSON body of a response, as one snapshot-able object. `keep` filters the raw body
    /// first (e.g. to this test's projects in a shared database), so other data never consumes id numbers.
    /// </summary>
    public async Task<JsonObject> Of(HttpResponseMessage response, Func<JsonNode?, JsonNode?>? keep = null)
    {
        var text = await response.Content.ReadAsStringAsync();
        JsonNode? body;
        try { body = string.IsNullOrWhiteSpace(text) ? null : Normalize(Canonicalize((keep ?? (n => n))(JsonNode.Parse(text)))); }
        catch (JsonException) { body = JsonValue.Create(NormalizeString(text.Length > 400 ? text[..400] + "…" : text)); }
        return new JsonObject
        {
            ["status"] = $"{(int)response.StatusCode} {response.StatusCode}",
            ["body"] = body,
        };
    }
}

public static class VerifyInit
{
    [ModuleInitializer]
    public static void Init()
    {
        // Snapshot does its own, more readable scrubbing
        VerifierSettings.DontScrubGuids();
        VerifierSettings.DontScrubDateTimes();
        VerifierSettings.UseStrictJson();
    }
}

public static class Json
{
    public static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        // readable French in snapshots (é, not an escape sequence); snapshots are never served to a browser
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static StringContent Body(object value) =>
        new(JsonSerializer.Serialize(value, Web), System.Text.Encoding.UTF8, "application/json");

    public static StringContent Body(JsonNode value) =>
        new(value.ToJsonString(Web), System.Text.Encoding.UTF8, "application/json");

    public static async Task<JsonNode> Read(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        if (response.StatusCode != HttpStatusCode.OK && response.StatusCode != HttpStatusCode.Created)
            throw new InvalidOperationException($"{(int)response.StatusCode}: {text}");
        return JsonNode.Parse(text)!;
    }
}
