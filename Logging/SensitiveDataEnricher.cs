using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Serilog.Core;
using Serilog.Events;

namespace sigao.api.Logging
{
    /// <summary>
    /// Last line of defence before any sink: every log event goes through it, whichever of the ~600 call sites wrote it.
    ///
    /// - Properties whose name says they hold a secret (password, token, secret, authorization, cookie, API key,
    ///   connection string) are replaced by <see cref="Redacted"/>.
    /// - E-mail addresses in any string value become a masked form plus a short stable hash
    ///   ("j***@sigao.ma#3f9a1c2b"): the person is not readable in the log, but repeated attempts on one account
    ///   (brute force, password-reset spam) can still be correlated. The user id, logged next to it where known,
    ///   stays the way to identify an account.
    /// - JSON Web Tokens and "Bearer …" values are redacted wherever they appear.
    /// - CR, LF and other control characters are escaped, so a value typed by a client (an e-mail field, a file
    ///   name, a search term) cannot forge extra lines in the text sinks (log injection).
    /// </summary>
    public sealed partial class SensitiveDataEnricher : ILogEventEnricher
    {
        public const string Redacted = "***REDACTED***";
        private const int MaxStringLength = 4000;

        private static readonly string[] SensitiveNameParts =
        [
            "password", "passwd", "pwd", "secret", "token", "authorization", "cookie", "apikey", "api_key",
            "connectionstring", "privatekey",
        ];

        [GeneratedRegex(@"(?<local>[A-Za-z0-9._%+\-]+)@(?<domain>[A-Za-z0-9.\-]+\.[A-Za-z]{2,})", RegexOptions.CultureInvariant)]
        private static partial Regex EmailPattern();

        [GeneratedRegex(@"eyJ[A-Za-z0-9_\-]+\.[A-Za-z0-9_\-]+\.[A-Za-z0-9_\-]+", RegexOptions.CultureInvariant)]
        private static partial Regex JwtPattern();

        [GeneratedRegex(@"(?i)\bBearer\s+[A-Za-z0-9_\-\.=+/]+", RegexOptions.CultureInvariant)]
        private static partial Regex BearerPattern();

        public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
        {
            // Copy first: AddOrUpdateProperty mutates the dictionary being enumerated
            foreach (var (name, value) in logEvent.Properties.ToArray())
            {
                var sanitized = IsSensitiveName(name) ? new ScalarValue(Redacted) : Sanitize(value);
                if (!ReferenceEquals(sanitized, value))
                    logEvent.AddOrUpdateProperty(new LogEventProperty(name, sanitized));
            }
        }

        public static bool IsSensitiveName(string name)
        {
            var lower = name.ToLowerInvariant();
            // "TokenCount"/"TokenExpiry"-style metadata is harmless, but nothing in SIGAO logs such a property and a
            // false positive only hides a value: err on the side of redaction.
            return SensitiveNameParts.Any(lower.Contains);
        }

        /// <summary>Returns the same instance when nothing changed, so untouched events are not rewritten.</summary>
        private static LogEventPropertyValue Sanitize(LogEventPropertyValue value)
        {
            switch (value)
            {
                case ScalarValue { Value: string s }:
                    var clean = SanitizeString(s);
                    return ReferenceEquals(clean, s) ? value : new ScalarValue(clean);

                case SequenceValue seq:
                    {
                        var items = seq.Elements.Select(Sanitize).ToArray();
                        return items.Where((v, i) => !ReferenceEquals(v, seq.Elements[i])).Any() ? new SequenceValue(items) : value;
                    }

                case StructureValue str:
                    {
                        var changed = false;
                        var props = str.Properties.Select(p =>
                        {
                            var v = IsSensitiveName(p.Name) ? new ScalarValue(Redacted) : Sanitize(p.Value);
                            if (!ReferenceEquals(v, p.Value)) changed = true;
                            return new LogEventProperty(p.Name, v);
                        }).ToArray();
                        return changed ? new StructureValue(props, str.TypeTag) : value;
                    }

                case DictionaryValue dict:
                    {
                        var changed = false;
                        var entries = dict.Elements.Select(kv =>
                        {
                            var v = kv.Key.Value is string k && IsSensitiveName(k) ? new ScalarValue(Redacted) : Sanitize(kv.Value);
                            if (!ReferenceEquals(v, kv.Value)) changed = true;
                            return new KeyValuePair<ScalarValue, LogEventPropertyValue>(kv.Key, v);
                        }).ToArray();
                        return changed ? new DictionaryValue(entries) : value;
                    }

                default:
                    return value;
            }
        }

        /// <summary>Masks e-mails and tokens and escapes control characters; returns the same instance when clean.</summary>
        public static string SanitizeString(string s)
        {
            var result = s;
            if (result.Length > MaxStringLength)
                result = result[..MaxStringLength] + "…[truncated]";
            if (result.Contains("eyJ", StringComparison.Ordinal))
                result = JwtPattern().Replace(result, "[JWT REDACTED]");
            if (result.Contains("earer", StringComparison.OrdinalIgnoreCase))
                result = BearerPattern().Replace(result, "Bearer " + Redacted);
            if (result.Contains('@'))
                result = EmailPattern().Replace(result, m => MaskEmail(m.Groups["local"].Value, m.Groups["domain"].Value));
            if (result.Any(char.IsControl))
                result = EscapeControlCharacters(result);
            return result == s ? s : result;
        }

        /// <summary>"jane.doe@sigao.ma" → "j***@sigao.ma#1a2b3c4d" (hash of the lower-cased address).</summary>
        public static string MaskEmail(string email)
        {
            var at = email.LastIndexOf('@');
            return at <= 0 ? Redacted : MaskEmail(email[..at], email[(at + 1)..]);
        }

        private static string MaskEmail(string local, string domain)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{local}@{domain}".ToLowerInvariant()));
            return $"{local[0]}***@{domain}#{Convert.ToHexString(hash, 0, 4).ToLowerInvariant()}";
        }

        private static string EscapeControlCharacters(string s)
        {
            var sb = new StringBuilder(s.Length + 8);
            foreach (var c in s)
            {
                switch (c)
                {
                    case '\r': sb.Append("\\r"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (char.IsControl(c)) sb.Append(CultureInfo.InvariantCulture, $"\\u{(int)c:x4}");
                        else sb.Append(c);
                        break;
                }
            }
            return sb.ToString();
        }
    }
}
