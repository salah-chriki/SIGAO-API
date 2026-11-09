using System.Globalization;
using System.Text;

namespace sigao.api.Utilities
{
    /// <summary>
    /// The one search rule of every list the app filters (GET users/page, projectMasters/page, projects/summary), the
    /// same as the client's lists filtered in the browser (SIGAO-3 src/lib/search-text.ts):
    /// - case and accents are ignored ("electricite" finds "Électricité"), and so are the spaces around the input;
    /// - the input is cut into words and a row matches when every word appears in at least one of its fields, in any
    ///   order ("tanger route" finds "Route de Tanger"); a one-character word must be a whole word ("lot a");
    /// - an empty input (or only spaces) matches everything.
    /// </summary>
    public static class SearchText
    {
        /// <summary>Lower-case, without accents, typographic apostrophes as plain ones, runs of spaces as one.</summary>
        public static string Normalize(string? text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            var decomposed = text.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);
            var space = false;
            foreach (var c in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                if (char.IsWhiteSpace(c))
                {
                    space = sb.Length > 0;
                    continue;
                }
                if (space)
                {
                    sb.Append(' ');
                    space = false;
                }
                sb.Append(c is '’' or '‘' or 'ʼ' ? '\'' : char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }

        /// <summary>The words of a search input, normalized; empty when there is nothing to search for.</summary>
        public static string[] Words(string? input) =>
            Normalize(input).Split(' ', StringSplitOptions.RemoveEmptyEntries);

        /// <summary>
        /// True when every word appears in one of the fields (no words: true). A one-character word must be a whole
        /// word of the field ("Lot A" is not found by every text that contains an "a").
        /// </summary>
        public static bool Matches(string[] words, params string?[] fields)
        {
            if (words.Length == 0) return true;
            var haystack = Normalize(string.Join(' ', fields.Where(f => !string.IsNullOrEmpty(f))));
            return words.All(w => w.Length == 1 ? HasWholeWord(haystack, w[0]) : haystack.Contains(w, StringComparison.Ordinal));
        }

        private static bool HasWholeWord(string haystack, char c)
        {
            for (var i = 0; i < haystack.Length; i++)
            {
                if (haystack[i] != c) continue;
                var before = i == 0 || !char.IsLetterOrDigit(haystack[i - 1]);
                var after = i == haystack.Length - 1 || !char.IsLetterOrDigit(haystack[i + 1]);
                if (before && after) return true;
            }
            return false;
        }
    }
}
