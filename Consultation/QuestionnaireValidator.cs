using System.Globalization;
using System.Text;

namespace sigao.api.Consultation
{
    /// <summary>A point as the participant sent it (before checks).</summary>
    public sealed class ConsultationItemInput
    {
        public string? Step { get; set; }
        public string? Theme { get; set; }
        public string? Title { get; set; }
        public string? CurrentSituation { get; set; }
        public string? ExpectedBehaviour { get; set; }
        public string? Stage { get; set; }
        public string? Impact { get; set; }
        public string? ImpactDetail { get; set; }
        public string? Example { get; set; }
        public string? Priority { get; set; }
    }

    /// <summary>What a valid submission keeps: answers of the questions shown, cleaned, and cleaned points.</summary>
    public sealed record ValidatedSubmission(
        string Service,
        IReadOnlyDictionary<string, IReadOnlyList<string>> Answers,
        IReadOnlyList<ConsultationItemInput> Items);

    /// <summary>
    /// Checks a submission against <see cref="Questionnaire"/>, the way the page does: which questions are shown (by
    /// service and by earlier answers), required ones, allowed choices, lengths and numbers, and the points. Answers to
    /// questions that are not shown are dropped; an unknown question is an error (the page never sends one). Error keys
    /// name the field: "answers.{key}", "items[{i}].{field}", "steps.{step}".
    /// </summary>
    public static class QuestionnaireValidator
    {
        public static (ValidatedSubmission? Result, Dictionary<string, string> Errors) Validate(
            IReadOnlyDictionary<string, List<string>?>? rawAnswers, IReadOnlyList<ConsultationItemInput>? rawItems)
        {
            var errors = new Dictionary<string, string>();
            var answers = new Dictionary<string, IReadOnlyList<string>>();

            foreach (var (key, values) in rawAnswers ?? new Dictionary<string, List<string>?>())
            {
                if (!Questionnaire.ByKey.TryGetValue(key, out var question))
                {
                    errors[$"answers.{key}"] = "Question inconnue.";
                    continue;
                }
                var cleaned = (values ?? []).Select(v => Clean(v)).Where(v => v.Length > 0).Distinct().ToList();
                if (cleaned.Count > 0) answers[key] = question.Type == "multi" ? cleaned : [cleaned[0]];
            }

            var service = answers.TryGetValue(Questionnaire.ServiceKey, out var s) ? s[0] : null;
            if (service == null || Questionnaire.ServiceOptions.All(o => o.Value != service))
            {
                errors[$"answers.{Questionnaire.ServiceKey}"] = "Choisissez votre service.";
                return (null, errors);
            }

            var kept = new Dictionary<string, IReadOnlyList<string>>();
            foreach (var question in Questionnaire.Questions)
            {
                if (!IsVisible(question, answers, service)) continue;
                var field = $"answers.{question.Key}";
                if (!answers.TryGetValue(question.Key, out var values))
                {
                    if (question.Required) errors[field] = question.Type is "single" or "multi" ? "Choisissez une réponse." : "Répondez à cette question.";
                    continue;
                }
                if (CheckAnswer(question, values, kept) is { } error) errors[field] = error;
                else kept[question.Key] = values;
            }

            var items = new List<ConsultationItemInput>();
            var list = rawItems ?? [];
            if (list.Count > Questionnaire.MaxItems)
                errors["items"] = $"Vous pouvez signaler au plus {Questionnaire.MaxItems} points par contribution.";
            for (var i = 0; i < Math.Min(list.Count, Questionnaire.MaxItems); i++)
                items.Add(CheckItem(list[i], i, errors));

            foreach (var step in Questionnaire.Steps)
            {
                if (step.RequireItemWhen == null) continue;
                var demanded = step.RequireItemWhen.Any(c => kept.TryGetValue(c.Key, out var v) && v.Intersect(c.AnyOf).Any());
                if (demanded && !items.Any(it => it.Step == step.Key))
                    errors[$"steps.{step.Key}"] = $"Vous avez indiqué un manque : décrivez-le dans au moins un point de l’étape « {step.Title} ».";
            }

            return errors.Count > 0 ? (null, errors) : (new ValidatedSubmission(service, kept, items), errors);
        }

        /// <summary>Is the question shown for this service and these answers (conditions on questions that are shown)?</summary>
        public static bool IsVisible(Question question, IReadOnlyDictionary<string, IReadOnlyList<string>> answers, string service)
        {
            if (question.Services != null && !question.Services.Contains(service)) return false;
            if (question.ShowIf == null) return true;
            return question.ShowIf.Any(c =>
                Questionnaire.ByKey.TryGetValue(c.Key, out var source)
                && IsVisible(source, answers, service)
                && answers.TryGetValue(c.Key, out var values)
                && values.Intersect(c.AnyOf).Any());
        }

        private static string? CheckAnswer(Question question, IReadOnlyList<string> values, Dictionary<string, IReadOnlyList<string>> kept)
        {
            switch (question.Type)
            {
                case "single":
                case "multi":
                    if (values.Any(v => question.Options!.All(o => o.Value != v))) return "Cette réponse ne fait pas partie des choix proposés.";
                    if (question.ExclusiveOption != null && values.Count > 1 && values.Contains(question.ExclusiveOption))
                        return "« Je ne sais pas » ne peut pas être coché avec d’autres réponses.";
                    return null;
                case "number":
                    if (!int.TryParse(values[0], NumberStyles.None, CultureInfo.InvariantCulture, out var n) || n < question.Min || n > question.Max)
                    {
                        return $"Indiquez un nombre entier entre {question.Min} et {question.Max}.";
                    }
                    if (question.MustExceed != null && kept.TryGetValue(question.MustExceed, out var other)
                        && int.TryParse(other[0], NumberStyles.None, CultureInfo.InvariantCulture, out var floor) && n <= floor)
                    {
                        return $"Le retard doit commencer après le délai normal ({floor} jours).";
                    }
                    return null;
                default:
                    return values[0].Length > question.MaxLength ? $"{question.MaxLength} caractères au maximum." : null;
            }
        }

        private static ConsultationItemInput CheckItem(ConsultationItemInput raw, int index, Dictionary<string, string> errors)
        {
            var item = new ConsultationItemInput
            {
                Step = Clean(raw.Step),
                Theme = Clean(raw.Theme),
                Title = Clean(raw.Title, singleLine: true),
                CurrentSituation = Clean(raw.CurrentSituation),
                ExpectedBehaviour = Clean(raw.ExpectedBehaviour),
                Stage = Clean(raw.Stage),
                Impact = Clean(raw.Impact),
                ImpactDetail = NullIfEmpty(Clean(raw.ImpactDetail)),
                Example = NullIfEmpty(Clean(raw.Example)),
                Priority = Clean(raw.Priority),
            };
            void Error(string field, string message) => errors[$"items[{index}].{field}"] = message;
            void Text(string field, string? value, int max, bool required)
            {
                if (string.IsNullOrEmpty(value))
                {
                    if (required) Error(field, "Ce champ est obligatoire.");
                }
                else if (value.Length > max)
                {
                    Error(field, $"{max} caractères au maximum.");
                }
            }
            void Choice(string field, string? value, IEnumerable<string> allowed, string message)
            {
                if (string.IsNullOrEmpty(value) || !allowed.Contains(value)) Error(field, message);
            }

            Choice("step", item.Step, Questionnaire.Steps.Where(s => s.DefaultTheme != null).Select(s => s.Key), "Étape du questionnaire inconnue.");
            Choice("theme", item.Theme, Questionnaire.ThemeOptions.Select(o => o.Value), "Choisissez un thème.");
            Text("title", item.Title, Questionnaire.ItemLimits.Title, true);
            Text("currentSituation", item.CurrentSituation, Questionnaire.ItemLimits.CurrentSituation, true);
            Text("expectedBehaviour", item.ExpectedBehaviour, Questionnaire.ItemLimits.ExpectedBehaviour, true);
            Choice("stage", item.Stage, Questionnaire.StageOptions.Select(o => o.Value), "Choisissez l’étape concernée.");
            Choice("impact", item.Impact, Questionnaire.ImpactOptions.Select(o => o.Value), "Choisissez l’impact.");
            Text("impactDetail", item.ImpactDetail, Questionnaire.ItemLimits.ImpactDetail, false);
            Text("example", item.Example, Questionnaire.ItemLimits.Example, false);
            Choice("priority", item.Priority, Questionnaire.PriorityOptions.Select(o => o.Value), "Choisissez une priorité.");
            return item;
        }

        private static string? NullIfEmpty(string value) => value.Length == 0 ? null : value;

        /// <summary>
        /// Plain text only: line breaks kept (one form), other control and format characters removed (they can hide or
        /// reorder text), surrounding spaces trimmed. Nothing is HTML-encoded here: pages display it as text.
        /// </summary>
        public static string Clean(string? value, bool singleLine = false)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            var builder = new StringBuilder(value.Length);
            foreach (var c in value.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n'))
            {
                if (c == '\n') builder.Append(singleLine ? ' ' : '\n');
                else if (c == '\t') builder.Append(' ');
                else if (!char.IsControl(c) && CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.Format) builder.Append(c);
            }
            return builder.ToString().Trim();
        }
    }
}
