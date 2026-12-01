using sigao.api.Utilities;

namespace Sigao.Api.Tests.Projects;

/// <summary>The search rule every list shares (and SIGAO-3 src/lib/search-text.ts reproduces).</summary>
public class SearchTextTests
{
    [Theory]
    [InlineData("electricite", true)]
    [InlineData("ÉLECTRICITÉ", true)]
    [InlineData("  tanger   route ", true)]
    [InlineData("route casablanca", false)]
    [InlineData("d'eau", true)]
    [InlineData("d’eau", true)]
    [InlineData("AO-12/2026", true)]
    [InlineData("", true)]
    [InlineData("   ", true)]
    [InlineData("xyz", false)]
    public void A_row_matches_when_every_word_is_in_one_of_its_fields(string input, bool expected)
    {
        Assert.Equal(expected, SearchText.Matches(SearchText.Words(input),
            "Route de Tanger — réseau d’eau", "ao-12/2026", null, "Électricité"));
    }

    [Theory]
    [InlineData("liste a", "Liste A", true)]
    [InlineData("liste a", "Liste B — Programme froid", false)]
    [InlineData("lot 2", "Lot 2 : chambres", true)]
    [InlineData("lot 2", "Lot 12", false)]
    [InlineData("12", "Lot 12", true)]
    public void A_one_character_word_is_a_whole_word(string input, string field, bool expected)
    {
        Assert.Equal(expected, SearchText.Matches(SearchText.Words(input), field));
    }

    [Fact]
    public void A_word_never_spans_two_fields()
    {
        Assert.False(SearchText.Matches(SearchText.Words("ab"), "a", "b"));
    }

    [Fact]
    public void Normalize_lowercases_strips_accents_and_collapses_spaces()
    {
        Assert.Equal("elevee d'eau x", SearchText.Normalize("  Élevée\td’eau   X "));
    }
}
