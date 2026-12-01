using sigao.api.Consultation;

namespace Sigao.Api.Tests.Consultation;

/// <summary>The questionnaire's rules, as the server applies them to every submission (Consultation/QuestionnaireValidator.cs).</summary>
public class ConsultationValidatorTests
{
    /// <summary>A complete, valid set of answers for an SM who used SIGAO.</summary>
    public static Dictionary<string, List<string>?> SmAnswers() => new()
    {
        ["profil.service"] = ["SM"],
        ["profil.function"] = ["Chef du service des marchés"],
        ["profil.usage"] = ["REGULIER"],
        ["circuit.match"] = ["OUI"],
        ["circuit.sm"] = ["OUI"],
        ["circuit.offline"] = ["NON"],
        ["circuit.paperRegister"] = ["NON"],
        ["informations.missingInfo"] = ["NON"],
        ["informations.missingDocs"] = ["NON"],
        ["informations.visaThreshold"] = ["UN_M"],
        ["informations.openingDelay"] = ["J21"],
        ["documents.requiredPieces"] = ["AVIS", "RC", "CPS", "NOTE"],
        ["documents.addAfterSubmit"] = ["OUI"],
        ["documents.expectedStages"] = ["OUI"],
        ["documents.reviewedPieces"] = ["TOUTES"],
        ["documents.reserves"] = ["AVANCE"],
        ["documents.reasonCategories"] = ["OUI"],
        ["documents.replaceRejected"] = ["DEPOSANT"],
        ["documents.signature"] = ["PORTAIL"],
        ["documents.archiveFreeze"] = ["OUI"],
        ["documents.retention"] = ["NSP"],
        ["suivi.visibility"] = ["3"],
        ["suivi.contractingSteps"] = ["SIGNATURE_TITULAIRE", "APPROBATION", "VISA"],
        ["suivi.stageName"] = ["APPEL_OFFRES"],
        ["suivi.priority"] = ["NON"],
        ["suivi.alertWho"] = ["DETENTEUR", "HIERARCHIE"],
        ["suivi.email"] = ["RESUME"],
        ["delais.normalDays"] = ["5"],
        ["delais.lateDays"] = ["10"],
        ["delais.lateMeaning"] = ["DELAI_ETAPE"],
        ["delais.returnClock"] = ["CONTINUE"],
        ["ergonomie.ease"] = ["3"],
        ["final.mayContact"] = ["OUI"],
    };

    public static ConsultationItemInput Item(string step = "suivi", string title = "Voir qui détient le dossier") => new()
    {
        Step = step,
        Theme = "SUIVI_DAO",
        Title = title,
        CurrentSituation = "Le nom de la personne n’apparaît pas.",
        ExpectedBehaviour = "Afficher le service et la personne qui détient le dossier.",
        Stage = "ALL",
        Impact = "RALENTIT",
        Priority = "IMPORTANT",
    };

    [Fact]
    public void A_complete_set_of_answers_is_accepted_and_kept()
    {
        var (result, errors) = QuestionnaireValidator.Validate(SmAnswers(), [Item()]);

        Assert.Empty(errors);
        Assert.Equal("SM", result!.Service);
        Assert.Equal(["SIGNATURE_TITULAIRE", "APPROBATION", "VISA"], result.Answers["suivi.contractingSteps"]);
        Assert.Single(result.Items);
    }

    [Fact]
    public void Questions_of_another_service_are_dropped_and_not_required()
    {
        var answers = SmAnswers();
        answers["circuit.ce"] = ["NON"]; // a CE question, sent by an SM
        var (result, errors) = QuestionnaireValidator.Validate(answers, []);

        Assert.Empty(errors);
        Assert.False(result!.Answers.ContainsKey("circuit.ce"));
    }

    [Fact]
    public void A_required_question_shown_by_an_earlier_answer_must_be_answered()
    {
        var answers = SmAnswers();
        answers["circuit.match"] = ["EN_PARTIE"];
        var (_, errors) = QuestionnaireValidator.Validate(answers, []);
        Assert.Contains("answers.circuit.matchDetail", errors.Keys);

        // not shown any more: its answer is dropped, not an error
        answers["circuit.match"] = ["OUI"];
        answers["circuit.matchDetail"] = ["un reste"];
        var (result, errors2) = QuestionnaireValidator.Validate(answers, []);
        Assert.Empty(errors2);
        Assert.False(result!.Answers.ContainsKey("circuit.matchDetail"));
    }

    [Fact]
    public void Someone_who_never_used_SIGAO_is_not_asked_to_rate_it()
    {
        var answers = SmAnswers();
        answers["profil.usage"] = ["JAMAIS"];
        answers.Remove("suivi.visibility");
        answers.Remove("ergonomie.ease");
        var (result, errors) = QuestionnaireValidator.Validate(answers, []);
        Assert.Empty(errors);
        Assert.False(result!.Answers.ContainsKey("ergonomie.ease"));
    }

    [Theory]
    [InlineData("profil.unknown", "x", "Question inconnue.")]
    [InlineData("circuit.offline", "PEUT_ETRE", "Cette réponse ne fait pas partie des choix proposés.")]
    [InlineData("delais.normalDays", "0", "Indiquez un nombre entier entre 1 et 120.")]
    [InlineData("delais.normalDays", "5,5", "Indiquez un nombre entier entre 1 et 120.")]
    [InlineData("delais.lateDays", "4", "Le retard doit commencer après le délai normal (5 jours).")]
    public void Wrong_answers_are_refused_with_the_field_named(string key, string value, string message)
    {
        var answers = SmAnswers();
        answers[key] = [value];
        var (result, errors) = QuestionnaireValidator.Validate(answers, []);
        Assert.Null(result);
        Assert.Equal(message, errors[$"answers.{key}"]);
    }

    [Fact]
    public void Dont_know_cannot_be_ticked_with_other_answers()
    {
        var answers = SmAnswers();
        answers["suivi.alertWho"] = ["DETENTEUR", "NSP"];
        var (_, errors) = QuestionnaireValidator.Validate(answers, []);
        Assert.Contains("answers.suivi.alertWho", errors.Keys);
    }

    [Fact]
    public void Texts_are_limited_and_cleaned_of_control_characters()
    {
        var answers = SmAnswers();
        answers["profil.function"] = [new string('a', 121)];
        Assert.Contains("answers.profil.function", QuestionnaireValidator.Validate(answers, []).Errors.Keys);

        answers["profil.function"] = ["  Chef\u0000 de‮ service\r\n "];
        var (result, _) = QuestionnaireValidator.Validate(answers, []);
        Assert.Equal("Chef de service", result!.Answers["profil.function"][0]);
        Assert.Equal("a\nb", QuestionnaireValidator.Clean("a\r\nb"));
        Assert.Equal("a b", QuestionnaireValidator.Clean("a\r\nb", singleLine: true));
    }

    [Fact]
    public void A_missing_item_reported_as_yes_needs_a_point_in_that_step()
    {
        var answers = SmAnswers();
        answers["informations.missingDocs"] = ["OUI"];
        var (_, errors) = QuestionnaireValidator.Validate(answers, [Item()]);
        Assert.Contains("steps.informations", errors.Keys);

        var (result, errors2) = QuestionnaireValidator.Validate(answers, [Item(step: "informations")]);
        Assert.Empty(errors2);
        Assert.NotNull(result);
    }

    [Fact]
    public void Points_are_checked_field_by_field_and_capped()
    {
        var bad = Item();
        bad.Title = "";
        bad.Stage = "EXECUTION"; // past contractualisation: not part of the app
        bad.Priority = "URGENT";
        bad.Step = "profil"; // takes no points
        var (_, errors) = QuestionnaireValidator.Validate(SmAnswers(), [bad]);
        Assert.Contains("items[0].title", errors.Keys);
        Assert.Contains("items[0].stage", errors.Keys);
        Assert.Contains("items[0].priority", errors.Keys);
        Assert.Contains("items[0].step", errors.Keys);

        var many = Enumerable.Range(0, Questionnaire.MaxItems + 1).Select(i => Item(title: $"Point {i}")).ToList();
        Assert.Contains("items", QuestionnaireValidator.Validate(SmAnswers(), many).Errors.Keys);
    }

    [Fact]
    public void Every_condition_and_rule_names_a_question_that_exists()
    {
        foreach (var q in Questionnaire.Questions)
        {
            Assert.Contains(q.Step, Questionnaire.Steps.Select(s => s.Key));
            foreach (var c in q.ShowIf ?? []) Assert.True(Questionnaire.ByKey.ContainsKey(c.Key), $"{q.Key} → {c.Key}");
            if (q.MustExceed != null) Assert.True(Questionnaire.ByKey.ContainsKey(q.MustExceed));
            if (q.Type is "single" or "multi") Assert.NotEmpty(q.Options!);
            if (q.Type is "text" or "textarea") Assert.NotNull(q.MaxLength);
        }
        foreach (var c in Questionnaire.Steps.SelectMany(s => s.RequireItemWhen ?? []))
            Assert.True(Questionnaire.ByKey.ContainsKey(c.Key));
    }
}
