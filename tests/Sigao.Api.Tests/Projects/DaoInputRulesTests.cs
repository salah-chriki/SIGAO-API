using sigao.api.DTOs;
using sigao.api.Models;
using sigao.api.Utilities;

namespace Sigao.Api.Tests.Projects;

/// <summary>The DAO form's rules on the server (Utilities/DaoInputRules.cs = SIGAO-3 src/lib/dao-form.ts).</summary>
public class DaoInputRulesTests
{
    private static Dao Valid() => new()
    {
        Title = "  Rénovation  ",
        Description = " desc ",
        Priority = "Moyenne",
        Nature = "Travaux",
        PassationMode = "AO",
        Lots = new List<Lot> { new() { LotNumber = "1", Title = " Lot A ", EstimatedBudget = 1250000.5m } },
    };

    [Fact]
    public void A_valid_dao_passes_and_its_text_is_trimmed()
    {
        var dao = Valid();
        DaoInputRules.NormalizeAndValidateNew(dao);
        Assert.Equal("Rénovation", dao.Title);
        Assert.Equal("desc", dao.Description);
        Assert.Equal("Lot A", dao.Lots.First().Title);
    }

    [Theory]
    [InlineData("no lot", "au moins un lot")]
    [InlineData("blank title", "titre de l’appel d’offres est obligatoire")]
    [InlineData("zero amount", "supérieur à 0")]
    [InlineData("negative amount", "supérieur à 0")]
    [InlineData("blank lot title", "le titre est obligatoire")]
    [InlineData("unknown priority", "La priorité « Urgente »")]
    [InlineData("long title", "200 caractères")]
    public void Each_broken_rule_is_refused_with_a_French_reason(string broken, string expected)
    {
        var dao = Valid();
        switch (broken)
        {
            case "no lot": dao.Lots.Clear(); break;
            case "blank title": dao.Title = "   "; break;
            case "zero amount": dao.Lots.First().EstimatedBudget = 0; break;
            case "negative amount": dao.Lots.First().EstimatedBudget = -5; break;
            case "blank lot title": dao.Lots.First().Title = " "; break;
            case "unknown priority": dao.Priority = "Urgente"; break;
            case "long title": dao.Title = new string('a', 201); break;
        }
        var error = Assert.Throws<ArgumentException>(() => DaoInputRules.NormalizeAndValidateNew(dao));
        Assert.Contains(expected, error.Message);
    }

    [Fact]
    public void An_update_refuses_a_bid_of_zero_but_accepts_older_lots_without_amount()
    {
        var dao = new DaoDto
        {
            Title = "Dossier",
            Lots = new List<LotDto> { new() { LotNumber = "1", Title = "", EstimatedBudget = 0 } },
        };
        DaoInputRules.ValidateUpdate(dao); // a legacy lot: not blocked

        dao.Lots.First().Bids.Add(new BidDto { CompanyName = "ACME", Amount = 0 });
        var error = Assert.Throws<ArgumentException>(() => DaoInputRules.ValidateUpdate(dao));
        Assert.Contains("montant de l’offre", error.Message);
    }
}
