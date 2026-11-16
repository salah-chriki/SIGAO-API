using sigao.api.DTOs;
using sigao.api.Utilities;

namespace Sigao.Api.Tests.Projects;

/// <summary>
/// When an « À vous : … » notification's turn is over: its step is no longer pending for the recipient's role, even when
/// the role is still waited on for a later step (the inbox's rules, DaoFollowUp).
/// </summary>
public class NotificationTurnsTests
{
    private static IReadOnlyList<DaoFollowUp.PendingAction> At(string stage, bool revised = false, params DashboardMarketDto[] markets) =>
        NotificationTurns.Steps(stage, markets, revised);

    [Fact]
    public void A_later_step_of_the_same_role_does_not_keep_an_earlier_one_open()
    {
        const string publish = "À vous : Signer, publier et transmettre l’appel d’offres — « Nettoyage ».";
        Assert.False(NotificationTurns.IsPassed(publish, "SM", At("READY_FOR_PUBLICATION")));
        // published: the SM is waited on again, to close the call for bids, but this step is done
        Assert.True(NotificationTurns.IsPassed(publish, "SM", At("TENDERING")));
    }

    [Fact]
    public void The_role_no_longer_waited_on_ends_its_turn()
    {
        const string validate = "À vous : Examiner le DAO — « Nettoyage ».";
        Assert.False(NotificationTurns.IsPassed(validate, "SM", At("VALIDATION_SM")));
        Assert.True(NotificationTurns.IsPassed(validate, "SM", At("VALIDATION_CE")));
    }

    [Fact]
    public void Wording_variants_still_match_their_step()
    {
        // the CE sent it back: the SM's step is « Examiner le DAO », said differently
        Assert.False(NotificationTurns.IsPassed($"À vous : {NotificationTurns.CeRemarksStep} — « X ».", "SM", At("VALIDATION_SM")));
        // a note after the step (« (Réserve du SB sur l’estimation) ») does not change it
        Assert.False(NotificationTurns.IsPassed("À vous : Signer, publier et transmettre l’appel d’offres (Réserve du SB sur l’estimation) — « X ».",
            "SM", At("READY_FOR_PUBLICATION")));
        // returned for correction: « Corriger », not « Compléter »
        Assert.False(NotificationTurns.IsPassed("À vous : Corriger le DAO retourné — « X ».", "ST", At("ELABORATION", revised: true)));
        Assert.True(NotificationTurns.IsPassed("À vous : Corriger le DAO retourné — « X ».", "ST", At("ELABORATION", revised: false)));
    }

    [Fact]
    public void At_contracting_each_market_step_counts_on_its_own()
    {
        var approve = new DashboardMarketDto { Id = "m1", Stage = "CONTRACTING", Contract = new() { SignedByHolder = true, SignedByST = true } };
        var holder = new DashboardMarketDto { Id = "m2", Stage = "CONTRACTING", Contract = new() { SignedByST = true } };
        var pending = At("CONTRACTING", false, approve, holder);
        // the inbox merges the two SM steps into « Faire avancer… »; each notification names one, still pending
        Assert.False(NotificationTurns.IsPassed("À vous : Approuver le marché — « X ».", "SM", pending));
        Assert.False(NotificationTurns.IsPassed("À vous : Enregistrer la signature du titulaire — « X ».", "SM", pending));
        Assert.True(NotificationTurns.IsPassed("À vous : Notifier l’ordre de service — « X ».", "SM", pending));
    }

    [Fact]
    public void Other_notifications_are_never_a_passed_turn()
    {
        Assert.False(NotificationTurns.IsPassed("Le DAO a été validé par le CE.", "SM", At("TENDERING")));
        Assert.False(NotificationTurns.IsPassed("À vous : Examiner le DAO", null, At("VALIDATION_CE")));
    }
}
