using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using sigao.api.Models;
using sigao.api.Services;

namespace Sigao.Api.Tests.Security;

/// <summary>
/// SEC-04 fuzz: random storage folders built from path-significant tokens; whatever StoreFileAsync accepts must land
/// under the storage root. Seeded, so a failure replays; raise Iterations (or SIGAO_FUZZ_ITERATIONS) for longer runs.
/// </summary>
public class StorageFolderFuzzTests
{
    private static readonly string[] Tokens =
        ["..", ".", "/", "\\", "a", "b1", " ", "C:", "C:\\", "\\\\?\\", "\\\\server\\share", "%2e%2e", "~", ":", "..\\..", "../", "*", "\0", "\u2025", "con", "a.", "\t"];

    private static int Iterations => int.TryParse(Environment.GetEnvironmentVariable("SIGAO_FUZZ_ITERATIONS"), out var n) ? n : 3000;

    [Fact]
    public async Task Accepted_folders_stay_under_the_storage_root()
    {
        var root = Path.Combine(Path.GetTempPath(), $"sigao-fuzz-{Guid.NewGuid():N}", "uploads", "documents");
        Directory.CreateDirectory(root);
        var outside = Path.GetDirectoryName(Path.GetDirectoryName(root))!;
        var service = new FileStorageService(Options.Create(new FileStorageOptions { StoragePath = root, AllowedMimeTypes = ["application/pdf"] }), NullLogger<FileStorageService>.Instance);
        var random = new Random(20261103);
        var escapes = new List<string>();
        try
        {
            for (var i = 0; i < Iterations; i++)
            {
                var folder = string.Concat(Enumerable.Range(0, random.Next(1, 7)).Select(_ => Tokens[random.Next(Tokens.Length)]));
                var bytes = "%PDF fuzz"u8.ToArray();
                var file = new FormFile(new MemoryStream(bytes), 0, bytes.Length, "File", "f.pdf") { Headers = new HeaderDictionary(), ContentType = "application/pdf" };
                var result = await service.StoreFileAsync(file, folder);
                if (result.Success && !Path.GetFullPath(result.FilePath!).StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    escapes.Add($"{folder} -> {Path.GetFullPath(result.FilePath!)}");
            }
            // anything written next to the storage root, rather than under it, escaped too
            escapes.AddRange(Directory.EnumerateFiles(outside, "*", SearchOption.AllDirectories)
                .Where(f => !f.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)));
            Assert.True(escapes.Count == 0, string.Join("\n", escapes.Take(20)));
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }
}
