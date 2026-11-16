namespace sigao.api.Consultation
{
    /// <summary>An answer that makes a question appear: the answer to <see cref="Key"/> is (or contains) one of <see cref="AnyOf"/>.</summary>
    public sealed record QuestionCondition(string Key, IReadOnlyList<string> AnyOf);

    public sealed record QuestionOption(string Value, string Label);

    /// <summary>
    /// One question. <see cref="Services"/> null means every service; <see cref="ShowIf"/> null means always shown,
    /// otherwise shown when any of its conditions holds. A question that is not shown is never required and its
    /// answer, if one is sent, is dropped.
    /// </summary>
    public sealed record Question
    {
        public required string Key { get; init; }
        public required string Step { get; init; }
        public required string Type { get; init; } // single | multi | text | textarea | number
        public required string Label { get; init; }
        public string? Hint { get; init; }
        public bool Required { get; init; }
        public IReadOnlyList<QuestionOption>? Options { get; init; }
        public int? MaxLength { get; init; }
        public int? Min { get; init; }
        public int? Max { get; init; }
        /// <summary>A number question whose answer must be greater than this other one's (when both are given).</summary>
        public string? MustExceed { get; init; }
        /// <summary>A choice that excludes the others in a multiple-choice question ("Je ne sais pas").</summary>
        public string? ExclusiveOption { get; init; }
        public IReadOnlyList<string>? Services { get; init; }
        public IReadOnlyList<QuestionCondition>? ShowIf { get; init; }
        /// <summary>The answer sets or confirms a business rule (shown in « Règles à confirmer »), never applied by itself.</summary>
        public bool RuleToConfirm { get; init; }
    }

    /// <summary>A step of the questionnaire; the ones with a theme take reported points.</summary>
    public sealed record QuestionnaireStep
    {
        public required string Key { get; init; }
        public required string Title { get; init; }
        public required string Intro { get; init; }
        /// <summary>Theme given to a point added in this step (changeable); null when the step takes no points.</summary>
        public string? DefaultTheme { get; init; }
        /// <summary>At least one point is required in this step when any of these answers is given.</summary>
        public IReadOnlyList<QuestionCondition>? RequireItemWhen { get; init; }
    }

    /// <summary>
    /// The consultation questionnaire: the only copy of the questions. The web page draws it from GET
    /// /api/consultation/questionnaire and the server checks every submission against it. Changing a question that
    /// people have already answered means raising <see cref="Version"/> (it is stored with each submission).
    /// </summary>
    public static class Questionnaire
    {
        /// <summary>2 (2026-11-16): the « Documents du dossier » step (document versions, reviews and archive).</summary>
        public const int Version = 2;

        public const string ServiceKey = "profil.service";
        public const string ServiceOtherKey = "profil.serviceOther";
        public const string FunctionKey = "profil.function";
        public const string MayContactKey = "final.mayContact";
        public const string FinalCommentKey = "final.comment";

        public const int MaxItems = 30;
        public const int MaxAttachmentsPerItem = 3;
        public const long MaxAttachmentBytes = 5L * 1024 * 1024;
        public const long MaxRequestAttachmentBytes = 15L * 1024 * 1024;
        public static readonly IReadOnlyList<string> AttachmentExtensions = [".png", ".jpg", ".jpeg", ".pdf"];

        private const string Yes = "OUI", No = "NON", Partly = "EN_PARTIE", DontKnow = "NSP", Other = "AUTRE";
        private static readonly QuestionOption YesOption = new(Yes, "Oui");
        private static readonly QuestionOption NoOption = new(No, "Non");
        private static readonly QuestionOption DontKnowOption = new(DontKnow, "Je ne sais pas");
        private static readonly QuestionOption OtherOption = new(Other, "Autre");
        private static readonly IReadOnlyList<QuestionOption> YesNo = [YesOption, NoOption];
        private static readonly IReadOnlyList<QuestionOption> YesNoDontKnow = [YesOption, NoOption, DontKnowOption];
        private static readonly IReadOnlyList<QuestionOption> YesPartlyNo = [YesOption, new(Partly, "En partie"), NoOption, DontKnowOption];
        private static readonly IReadOnlyList<QuestionOption> Scale =
            [new("1", "Pas du tout"), new("2", "Difficilement"), new("3", "Plutôt oui"), new("4", "Tout à fait")];

        private static QuestionCondition When(string key, params string[] values) => new(key, values);
        private static readonly QuestionCondition HasUsedSigao = When("profil.usage", "PARFOIS", "REGULIER");

        public static readonly IReadOnlyList<QuestionOption> ServiceOptions =
        [
            new("SM", "Service des marchés (SM)"),
            new("ST", "Service technique (ST)"),
            new("SB", "Service budget (SB)"),
            new("CE", "Contrôleur d’État (CE)"),
            new("SOR", "Service ordonnateur (SOR)"),
            new("TP", "Trésorier payeur (TP)"),
            new(Other, "Autre service"),
        ];

        /// <summary>The stages of the app's workflow (it ends at contractualisation), plus the two answers that are not one stage.</summary>
        public static readonly IReadOnlyList<QuestionOption> StageOptions =
        [
            new("ELABORATION", "Élaboration"),
            new("VALIDATION_SM", "Examen SM"),
            new("VALIDATION_CE", "Validation CE"),
            new("VALIDATION_ESTIMATION_SB", "Validation estimation SB"),
            new("READY_FOR_PUBLICATION", "Prêt pour publication"),
            new("TENDERING", "Appel d’offres"),
            new("AWARDING", "Attribution"),
            new("CONTRACTING", "Contractualisation"),
            new("ALL", "Toutes les étapes"),
            new("OUTSIDE", "Hors circuit SIGAO"),
        ];

        public static readonly IReadOnlyList<QuestionOption> ThemeOptions =
        [
            new("CIRCUIT", "Circuit de validation"),
            new("INFORMATION", "Information manquante"),
            new("DOCUMENT", "Document manquant"),
            new("FONCTIONNALITE", "Fonctionnalité manquante"),
            new("SUIVI_DAO", "Suivi des DAO"),
            new("DELAIS", "Délais et goulets"),
            new("ERGONOMIE", "Ergonomie"),
            new(Other, "Autre"),
        ];

        public static readonly IReadOnlyList<QuestionOption> ImpactOptions =
        [
            new("BLOQUE", "Bloque le traitement"),
            new("RALENTIT", "Ralentit le traitement"),
            new("RISQUE_ERREUR", "Risque d’erreur"),
            new("CONFORT", "Confort d’utilisation"),
        ];

        public static readonly IReadOnlyList<QuestionOption> PriorityOptions =
        [
            new("BLOQUANT", "Bloquant"),
            new("IMPORTANT", "Important"),
            new("SOUHAITABLE", "Souhaitable"),
        ];

        public static readonly IReadOnlyList<QuestionOption> StatusOptions =
        [
            new(Models.FeedbackStatuses.New, "Nouveau"),
            new(Models.FeedbackStatuses.InAnalysis, "En analyse"),
            new(Models.FeedbackStatuses.Accepted, "Retenu comme exigence"),
            new(Models.FeedbackStatuses.OutOfScope, "Hors périmètre"),
            new(Models.FeedbackStatuses.Duplicate, "Doublon"),
            new(Models.FeedbackStatuses.Done, "Traité"),
        ];

        /// <summary>The stages each service handles (lib/follow-up.ts STAGE_HOLDERS), shown in the « Circuit » step.</summary>
        public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> ServiceStages = new Dictionary<string, IReadOnlyList<string>>
        {
            ["ST"] = ["ELABORATION", "CONTRACTING"],
            ["SM"] = ["VALIDATION_SM", "READY_FOR_PUBLICATION", "TENDERING", "AWARDING", "CONTRACTING"],
            ["CE"] = ["VALIDATION_CE"],
            ["SB"] = ["VALIDATION_ESTIMATION_SB", "CONTRACTING"],
            ["SOR"] = [],
            ["TP"] = [],
            [Other] = ["ELABORATION", "VALIDATION_SM", "VALIDATION_CE", "VALIDATION_ESTIMATION_SB", "READY_FOR_PUBLICATION", "TENDERING", "AWARDING", "CONTRACTING"],
        };

        public static readonly IReadOnlyList<QuestionnaireStep> Steps =
        [
            new()
            {
                Key = "profil",
                Title = "Votre profil",
                Intro = "Ces informations permettent de rattacher vos réponses à votre service et d’afficher les questions qui le concernent.",
            },
            new()
            {
                Key = "circuit",
                Title = "Le circuit de validation",
                Intro = "Voici les étapes que votre service traite dans SIGAO. Dites-nous si elles correspondent à votre pratique.",
                DefaultTheme = "CIRCUIT",
            },
            new()
            {
                Key = "informations",
                Title = "Informations et documents manquants",
                Intro = "Les informations à saisir ou à consulter, et les documents à joindre aux dossiers.",
                DefaultTheme = "INFORMATION",
                RequireItemWhen = [When("informations.missingInfo", Yes), When("informations.missingDocs", Yes)],
            },
            new()
            {
                Key = "documents",
                Title = "Documents du dossier",
                Intro = "Les pièces du DAO : lesquelles sont exigées, qui les dépose, qui les examine et comment elles sont conservées. Plusieurs questions confirment des règles que SIGAO applique aujourd’hui par hypothèse : la règle actuelle est indiquée dans la question.",
                DefaultTheme = "DOCUMENT",
            },
            new()
            {
                Key = "fonctionnalites",
                Title = "Fonctionnalités manquantes",
                Intro = "Ce que vous faites encore hors de SIGAO et que l’application pourrait prendre en charge.",
                DefaultTheme = "FONCTIONNALITE",
            },
            new()
            {
                Key = "suivi",
                Title = "Suivi des DAO",
                Intro = "Savoir où en est un dossier, qui doit agir, et être prévenu au bon moment.",
                DefaultTheme = "SUIVI_DAO",
            },
            new()
            {
                Key = "delais",
                Title = "Délais et goulets",
                Intro = "Les étapes où les dossiers attendent, et ce qui est normal ou en retard pour votre service.",
                DefaultTheme = "DELAIS",
            },
            new()
            {
                Key = "ergonomie",
                Title = "Ergonomie",
                Intro = "La facilité d’utilisation des écrans de SIGAO.",
                DefaultTheme = "ERGONOMIE",
            },
            new()
            {
                Key = "final",
                Title = "Remarques finales",
                Intro = "Un dernier mot avant le récapitulatif.",
            },
        ];

        public static readonly IReadOnlyList<Question> Questions =
        [
            // ── Profil ──
            new() { Key = ServiceKey, Step = "profil", Type = "single", Required = true, Label = "Votre service", Options = ServiceOptions },
            new() { Key = ServiceOtherKey, Step = "profil", Type = "text", Required = true, MaxLength = 120, Label = "Précisez votre service", ShowIf = [When(ServiceKey, Other)] },
            new() { Key = FunctionKey, Step = "profil", Type = "text", Required = true, MaxLength = 120, Label = "Votre fonction", Hint = "Par exemple : chef de service, cadre chargé des marchés, ingénieur…" },
            new()
            {
                Key = "profil.experience", Step = "profil", Type = "single", Label = "Votre expérience des marchés publics",
                Options = [new("MOINS_2", "Moins de 2 ans"), new("DEUX_CINQ", "De 2 à 5 ans"), new("PLUS_5", "Plus de 5 ans")],
            },
            new()
            {
                Key = "profil.usage", Step = "profil", Type = "single", Required = true, Label = "Avez-vous utilisé SIGAO pendant les essais ?",
                Options = [new("JAMAIS", "Pas encore"), new("PARFOIS", "Quelques fois"), new("REGULIER", "Régulièrement")],
            },

            // ── Circuit ──
            new() { Key = "circuit.match", Step = "circuit", Type = "single", Required = true, Label = "Ces étapes correspondent-elles à votre pratique ?", Options = YesPartlyNo, Services = ["ST", "SM", "CE", "SB", Other] },
            new() { Key = "circuit.matchDetail", Step = "circuit", Type = "textarea", Required = true, MaxLength = 2000, Label = "Quelles étapes manquent, sont en trop ou dans le mauvais ordre ?", ShowIf = [When("circuit.match", Partly, No)] },
            new() { Key = "circuit.st", Step = "circuit", Type = "single", Required = true, Services = ["ST"], Options = YesPartlyNo, Label = "La préparation du dossier (CPS, RC, estimation) suit-elle le même ordre que dans SIGAO ?" },
            new() { Key = "circuit.sm", Step = "circuit", Type = "single", Required = true, Services = ["SM"], Options = YesPartlyNo, Label = "Les contrôles avant publication (pièces, signatures, avis) sont-ils complets ?" },
            new() { Key = "circuit.ce", Step = "circuit", Type = "single", Required = true, Services = ["CE"], Options = YesPartlyNo, Label = "Les motifs de retour proposés par SIGAO couvrent-ils les cas que vous rencontrez ?" },
            new() { Key = "circuit.sb", Step = "circuit", Type = "single", Required = true, Services = ["SB"], Options = YesPartlyNo, Label = "Le contrôle de l’estimation et la réservation budgétaire reflètent-ils votre procédure ?" },
            new()
            {
                Key = "circuit.serviceDetail", Step = "circuit", Type = "textarea", Required = true, MaxLength = 2000, Label = "Que faudrait-il changer ?",
                ShowIf = [When("circuit.st", Partly, No), When("circuit.sm", Partly, No), When("circuit.ce", Partly, No), When("circuit.sb", Partly, No)],
            },
            new() { Key = "circuit.offline", Step = "circuit", Type = "single", Required = true, Options = YesNo, Label = "Des visas ou validations se font-ils encore hors SIGAO (papier, e-mail, parapheur) ?" },
            new() { Key = "circuit.offlineDetail", Step = "circuit", Type = "textarea", Required = true, MaxLength = 2000, Label = "Lesquels, et à quelle étape ?", ShowIf = [When("circuit.offline", Yes)] },
            new()
            {
                Key = "circuit.paymentView", Step = "circuit", Type = "single", Required = true, Services = ["SOR", "TP"], Options = YesNoDontKnow, RuleToConfirm = true,
                Label = "Le paiement se fait hors de SIGAO. Avez-vous besoin de consulter dans SIGAO les marchés signés (en lecture seule) ?",
            },
            new() { Key = "circuit.paymentViewDetail", Step = "circuit", Type = "textarea", MaxLength = 1000, Label = "Quelles informations vous seraient utiles ?", ShowIf = [When("circuit.paymentView", Yes)] },
            new()
            {
                Key = "circuit.paperRegister", Step = "circuit", Type = "single", Required = true, Options = YesNo, RuleToConfirm = true,
                Label = "Tenez-vous un registre ou des bordereaux papier des transmissions entre services ?",
                Hint = "Si oui, un extrait anonymisé (photo ou PDF) nous aiderait à vérifier les délais mesurés par SIGAO : joignez-le à un point de cette étape.",
            },

            // ── Informations et documents ──
            new() { Key = "informations.missingInfo", Step = "informations", Type = "single", Required = true, Options = YesNo, Label = "Manque-t-il des informations à saisir ou à consulter dans SIGAO ?" },
            new() { Key = "informations.missingDocs", Step = "informations", Type = "single", Required = true, Options = YesNo, Label = "Manque-t-il des types de documents ?" },
            new()
            {
                Key = "informations.visaThreshold", Step = "informations", Type = "single", Required = true, Services = ["SM", "SB"], RuleToConfirm = true,
                Label = "À partir de quel montant un marché est-il soumis au visa ?",
                Options = [new("UN_M", "1 000 000 MAD"), new("DEUX_CINQ_M", "2 500 000 MAD"), OtherOption, DontKnowOption],
            },
            new() { Key = "informations.visaThresholdOther", Step = "informations", Type = "text", Required = true, MaxLength = 60, Label = "Montant (MAD)", ShowIf = [When("informations.visaThreshold", Other)] },
            new()
            {
                Key = "informations.visaReference", Step = "informations", Type = "text", MaxLength = 200, Label = "Texte de référence (article, circulaire…)",
                ShowIf = [When("informations.visaThreshold", "UN_M", "DEUX_CINQ_M", Other)],
            },
            new()
            {
                Key = "informations.openingDelay", Step = "informations", Type = "single", Required = true, Services = ["SM"], RuleToConfirm = true,
                Label = "Quel délai minimal appliquez-vous entre la publication de l’avis et l’ouverture des plis ?",
                Options = [new("J21", "21 jours"), new("J40", "40 jours"), new("SELON_MONTANT", "Selon le montant"), OtherOption, DontKnowOption],
            },
            new() { Key = "informations.openingDelayDetail", Step = "informations", Type = "textarea", Required = true, MaxLength = 1000, Label = "Précisez (seuils, nombre de jours)", ShowIf = [When("informations.openingDelay", "SELON_MONTANT", Other)] },
            new()
            {
                Key = "informations.openingDelayReference", Step = "informations", Type = "text", MaxLength = 200, Label = "Texte de référence (article, circulaire…)",
                ShowIf = [When("informations.openingDelay", "J21", "J40", "SELON_MONTANT", Other)],
            },

            // ── Documents du dossier (document versions, reviews and archive, 2026-11-16) ──
            new()
            {
                Key = "documents.requiredPieces", Step = "documents", Type = "multi", Required = true, Services = ["ST", "SM", "CE", "SB", Other], RuleToConfirm = true, ExclusiveOption = DontKnow,
                Label = "Quelles pièces doivent être présentes avant que le dossier soit soumis au service des marchés ?",
                Hint = "SIGAO exige aujourd’hui l’avis, le RC, le CPS et la note de présentation.",
                Options =
                [
                    new("AVIS", "Avis de l’appel d’offres"),
                    new("RC", "Règlement de consultation (RC)"),
                    new("CPS", "Cahier des prescriptions spéciales (CPS)"),
                    new("NOTE", "Note de présentation"),
                    new("ESTIMATION", "Estimation (détail estimatif)"),
                    new("BORDEREAU", "Bordereau des prix"),
                    new("PLANS", "Plans et pièces techniques"),
                    OtherOption,
                    DontKnowOption,
                ],
            },
            new() { Key = "documents.requiredPiecesOther", Step = "documents", Type = "text", Required = true, MaxLength = 300, Label = "Quelles autres pièces ?", ShowIf = [When("documents.requiredPieces", Other)] },
            new()
            {
                Key = "documents.requiredPiecesReference", Step = "documents", Type = "text", MaxLength = 200, Label = "Texte de référence (article, circulaire…)",
                ShowIf = [When("documents.requiredPieces", "AVIS", "RC", "CPS", "NOTE", "ESTIMATION", "BORDEREAU", "PLANS", Other)],
            },
            new()
            {
                Key = "documents.addAfterSubmit", Step = "documents", Type = "single", Required = true, Services = ["ST", "SM", "CE"], Options = YesNoDontKnow, RuleToConfirm = true,
                Label = "Une pièce exigée peut-elle encore être ajoutée après la soumission (par exemple à la demande du SM ou du CE) ?",
            },
            new()
            {
                Key = "documents.expectedStages", Step = "documents", Type = "single", Required = true, Services = ["ST", "SM"], Options = YesPartlyNo, RuleToConfirm = true,
                Label = "SIGAO attend l’accord du DG avant la publication, le marché à la contractualisation et l’ordre de service au démarrage. Est-ce exact ?",
            },
            new() { Key = "documents.expectedStagesDetail", Step = "documents", Type = "textarea", Required = true, MaxLength = 1000, Label = "Quelle pièce, à quelle étape ?", ShowIf = [When("documents.expectedStages", Partly, No)] },
            new()
            {
                Key = "documents.reviewedPieces", Step = "documents", Type = "multi", Required = true, Services = ["SM", "CE", "SB"], RuleToConfirm = true, ExclusiveOption = DontKnow,
                Label = "À votre étape, quelles pièces votre service examine-t-il une par une (conforme ou non conforme) ?",
                Hint = "Aujourd’hui : le SM et le CE examinent toutes les pièces, le SB le CPS et la note de présentation.",
                Options =
                [
                    new("TOUTES", "Toutes les pièces"),
                    new("AVIS", "Avis de l’appel d’offres"),
                    new("RC", "Règlement de consultation (RC)"),
                    new("CPS", "Cahier des prescriptions spéciales (CPS)"),
                    new("NOTE", "Note de présentation"),
                    new("ESTIMATION", "Estimation et bordereau des prix"),
                    DontKnowOption,
                ],
            },
            new()
            {
                Key = "documents.reserves", Step = "documents", Type = "single", Required = true, Services = ["SM", "CE", "SB"], RuleToConfirm = true,
                Label = "Une pièce jugée « conforme avec réserves » doit…",
                Options =
                [
                    new("AVANCE", "laisser avancer le dossier ; les réserves sont corrigées dans la version suivante (règle actuelle)"),
                    new("BLOQUE", "bloquer le dossier jusqu’à la correction"),
                    new("SANS_RESERVES", "nous n’émettons pas de réserves : conforme ou non conforme seulement"),
                    DontKnowOption,
                ],
            },
            new()
            {
                Key = "documents.reasonCategories", Step = "documents", Type = "single", Required = true, Services = ["SM", "SB"], Options = YesPartlyNo,
                Label = "Les motifs proposés pour une pièce non conforme couvrent-ils vos cas ?",
                Hint = "Pièce incomplète, non-conformité réglementaire, incohérence entre pièces, erreur matérielle, forme (non signée, illisible), mauvaise pièce ou version, autre.",
            },
            new() { Key = "documents.reasonCategoriesDetail", Step = "documents", Type = "textarea", Required = true, MaxLength = 1000, Label = "Quels motifs manquent ou sont à reformuler ?", ShowIf = [When("documents.reasonCategories", Partly, No)] },
            new()
            {
                Key = "documents.replaceRejected", Step = "documents", Type = "single", Required = true, Services = ["ST", "SM", Other], RuleToConfirm = true,
                Label = "Quand une pièce est jugée non conforme, qui doit pouvoir en déposer une nouvelle version ?",
                Options =
                [
                    new("DEPOSANT", "Seulement la personne qui l’a déposée (règle actuelle)"),
                    new("SERVICE", "Toute personne du service qui prépare le dossier"),
                    new("DEPOSANT_CHEF", "La personne qui l’a déposée ou son chef de service"),
                    DontKnowOption,
                ],
            },
            new()
            {
                Key = "documents.addAtStage", Step = "documents", Type = "single", Services = ["SM", "CE", "SB"],
                Label = "À votre étape, ajoutez-vous vous-même des pièces au dossier ?",
                Options = [new("SOUVENT", "Souvent"), new("RAREMENT", "Rarement"), new("JAMAIS", "Jamais")],
            },
            new()
            {
                Key = "documents.signature", Step = "documents", Type = "single", Required = true, Services = ["ST", "SM", "CE", "SB"], RuleToConfirm = true,
                Label = "Où les pièces sont-elles signées ou visées ?",
                Hint = "SIGAO enregistre l’empreinte (SHA-256) de chaque version mais ne gère pas la signature électronique.",
                Options =
                [
                    new("PORTAIL", "Sur le portail des marchés publics (signature électronique)"),
                    new("PAPIER", "Sur papier, puis numérisées"),
                    new("LES_DEUX", "Les deux, selon la pièce"),
                    new("AUCUNE", "Elles ne sont pas signées à ce stade"),
                    DontKnowOption,
                ],
            },
            new()
            {
                Key = "documents.archiveFreeze", Step = "documents", Type = "single", Required = true, Services = ["ST", "SM", "SB"], RuleToConfirm = true,
                Label = "SIGAO archive le dossier et fige ses documents à la fin de la contractualisation. Est-ce le bon moment ?",
                Options =
                [
                    new("OUI", "Oui"),
                    new("ATTRIBUTION", "Plus tôt, dès l’attribution"),
                    new("EXECUTION", "Plus tard, après l’exécution du marché"),
                    DontKnowOption,
                ],
            },
            new()
            {
                Key = "documents.retention", Step = "documents", Type = "single", Required = true, Options = YesNoDontKnow, RuleToConfirm = true,
                Label = "L’ONSSA dispose-t-il d’un calendrier de conservation qui fixe combien de temps garder un dossier de marché ?",
                Hint = "Prévu par la loi n° 69-99 sur les archives (article 9). SIGAO ne supprime rien en attendant.",
            },
            new() { Key = "documents.retentionWho", Step = "documents", Type = "text", MaxLength = 200, Label = "Qui le détient (service, référence du document) ?", ShowIf = [When("documents.retention", Yes)] },
            new() { Key = "documents.retentionDuration", Step = "documents", Type = "text", MaxLength = 200, Label = "Durée prévue pour un dossier de marché, si vous la connaissez", ShowIf = [When("documents.retention", Yes)] },
            new()
            {
                Key = "documents.formats", Step = "documents", Type = "multi", Label = "En plus du PDF, de Word et d’Excel, quels formats devez-vous joindre ?", ExclusiveOption = "AUCUN",
                Options =
                [
                    new("AUCUN", "Aucun autre"),
                    new("IMAGES", "Photos ou scans (JPG, PNG)"),
                    new("PLANS", "Plans (DWG, DXF)"),
                    new("ZIP", "Archives (ZIP)"),
                    OtherOption,
                ],
            },
            new() { Key = "documents.formatsOther", Step = "documents", Type = "text", Required = true, MaxLength = 200, Label = "Quels autres formats ?", ShowIf = [When("documents.formats", Other)] },
            new() { Key = "documents.maxSize", Step = "documents", Type = "single", Options = YesNoDontKnow, Label = "La taille maximale de 10 Mo par fichier vous suffit-elle ?" },
            new() { Key = "documents.maxSizeNeeded", Step = "documents", Type = "text", MaxLength = 60, Label = "Quelle taille vous faudrait-il, et pour quelles pièces ?", ShowIf = [When("documents.maxSize", No)] },

            // ── Fonctionnalités ──
            new()
            {
                Key = "fonctionnalites.outside", Step = "fonctionnalites", Type = "multi", Label = "Quelles tâches faites-vous encore hors de SIGAO (Excel, e-mail, papier) ?",
                Options =
                [
                    new("SUIVI_DELAIS", "Suivi des délais"),
                    new("TABLEAUX_BORD", "Tableaux de bord"),
                    new("COURRIERS_PV", "Courriers et procès-verbaux"),
                    new("SOUMISSIONNAIRES", "Échanges avec les soumissionnaires"),
                    new("ARCHIVAGE", "Archivage"),
                    OtherOption,
                ],
            },
            new() { Key = "fonctionnalites.outsideOther", Step = "fonctionnalites", Type = "text", Required = true, MaxLength = 300, Label = "Quelles autres tâches ?", ShowIf = [When("fonctionnalites.outside", Other)] },

            // ── Suivi des DAO ──
            new() { Key = "suivi.visibility", Step = "suivi", Type = "single", Required = true, Options = Scale, Label = "Voyez-vous facilement où en est un dossier et qui doit agir ?", ShowIf = [HasUsedSigao] },
            new() { Key = "suivi.alertsWanted", Step = "suivi", Type = "textarea", MaxLength = 1000, Label = "Quelles alertes ou notifications vous seraient utiles ?" },
            new()
            {
                Key = "suivi.contractingSteps", Step = "suivi", Type = "multi", Required = true, Services = ["SM", "ST"], RuleToConfirm = true, ExclusiveOption = DontKnow,
                Label = "Quelles étapes composent la contractualisation chez vous ?",
                Options =
                [
                    new("APPROBATION", "Approbation"),
                    new("VISA", "Visa"),
                    new("SIGNATURE_TITULAIRE", "Signature du titulaire"),
                    new("ENREGISTREMENT", "Enregistrement"),
                    new("NOTIFICATION", "Notification"),
                    new("OS_COMMENCEMENT", "Ordre de service de commencement"),
                    OtherOption,
                    DontKnowOption,
                ],
            },
            new()
            {
                Key = "suivi.contractingOrder", Step = "suivi", Type = "textarea", MaxLength = 1000, Label = "Dans quel ordre ?", Hint = "Par exemple : signature du titulaire → approbation → visa → notification.",
                ShowIf = [When("suivi.contractingSteps", "APPROBATION", "VISA", "SIGNATURE_TITULAIRE", "ENREGISTREMENT", "NOTIFICATION", "OS_COMMENCEMENT", Other)],
            },
            new()
            {
                Key = "suivi.stageName", Step = "suivi", Type = "single", Required = true, RuleToConfirm = true,
                Label = "Quel nom donnez-vous à l’étape entre la publication de l’avis et l’ouverture des plis ?",
                Options = [new("APPEL_OFFRES", "Appel d’offres"), new("LANCEMENT", "Lancement"), new("CONSULTATION", "Consultation"), OtherOption, DontKnowOption],
            },
            new() { Key = "suivi.stageNameOther", Step = "suivi", Type = "text", Required = true, MaxLength = 60, Label = "Quel nom ?", ShowIf = [When("suivi.stageName", Other)] },
            new() { Key = "suivi.priority", Step = "suivi", Type = "single", Required = true, Services = ["ST", "SM"], Options = YesNoDontKnow, RuleToConfirm = true, Label = "Avez-vous besoin de marquer un dossier comme prioritaire ou urgent ?" },
            new() { Key = "suivi.priorityWho", Step = "suivi", Type = "text", Required = true, MaxLength = 200, Label = "Qui en décide ?", ShowIf = [When("suivi.priority", Yes)] },
            new()
            {
                Key = "suivi.alertWho", Step = "suivi", Type = "multi", Required = true, RuleToConfirm = true, ExclusiveOption = DontKnow,
                Label = "Quand un dossier dépasse son délai, qui doit être alerté ?",
                Options = [new("DETENTEUR", "Le service qui détient le dossier"), new("HIERARCHIE", "Sa hiérarchie"), new("SM", "Le service des marchés"), DontKnowOption],
            },
            new()
            {
                Key = "suivi.email", Step = "suivi", Type = "single", Required = true, RuleToConfirm = true, Label = "Souhaitez-vous recevoir aussi les notifications par e-mail ?",
                Options = [new("NON", "Non, dans SIGAO seulement"), new("RESUME", "Un résumé quotidien"), new("CHAQUE", "À chaque événement")],
            },

            // ── Délais et goulets ──
            new() { Key = "delais.waitStages", Step = "delais", Type = "multi", Label = "À quelles étapes les dossiers attendent-ils le plus ?", Options = StageOptions.Take(8).ToList() },
            new()
            {
                Key = "delais.causes", Step = "delais", Type = "multi", Label = "Quelles en sont les causes principales ?",
                Options =
                [
                    new("PIECES", "Pièces manquantes ou incomplètes"),
                    new("ALLERS_RETOURS", "Allers-retours entre services"),
                    new("SIGNATAIRES", "Disponibilité des signataires"),
                    new("BUDGET", "Budget (crédits, réservation)"),
                    OtherOption,
                ],
            },
            new() { Key = "delais.causesOther", Step = "delais", Type = "text", Required = true, MaxLength = 300, Label = "Quelles autres causes ?", ShowIf = [When("delais.causes", Other)] },
            new()
            {
                Key = "delais.normalDays", Step = "delais", Type = "number", Min = 1, Max = 120, Services = ["ST", "SM", "CE", "SB"], RuleToConfirm = true,
                Label = "Pour votre étape, combien de jours ouvrés sont normaux pour traiter un dossier ?", Hint = "Laissez vide si vous ne savez pas.",
            },
            new()
            {
                Key = "delais.lateDays", Step = "delais", Type = "number", Min = 1, Max = 240, Services = ["ST", "SM", "CE", "SB"], RuleToConfirm = true, MustExceed = "delais.normalDays",
                Label = "À partir de combien de jours ouvrés est-ce un retard ?", Hint = "Laissez vide si vous ne savez pas.",
            },
            new()
            {
                Key = "delais.lateMeaning", Step = "delais", Type = "single", Required = true, RuleToConfirm = true, Label = "Pour vous, un dossier est « en retard » quand…",
                Options =
                [
                    new("DELAI_ETAPE", "il dépasse le délai de traitement de son étape"),
                    new("DATE_LANCEMENT", "il dépasse sa date de lancement prévue"),
                    new("LES_DEUX", "les deux"),
                    OtherOption,
                    DontKnowOption,
                ],
            },
            new() { Key = "delais.lateMeaningOther", Step = "delais", Type = "text", Required = true, MaxLength = 300, Label = "Précisez", ShowIf = [When("delais.lateMeaning", Other)] },
            new()
            {
                Key = "delais.returnClock", Step = "delais", Type = "single", Required = true, Services = ["ST", "SM", "CE"], RuleToConfirm = true,
                Label = "Lors d’un renvoi pour correction, le délai de traitement doit-il…",
                Options = [new("ZERO", "repartir de zéro"), new("CONTINUE", "continuer à courir"), DontKnowOption],
            },
            new() { Key = "delais.thresholdsRealistic", Step = "delais", Type = "single", Options = YesNoDontKnow, Label = "Les délais cibles affichés dans SIGAO vous semblent-ils réalistes ?", ShowIf = [HasUsedSigao] },
            new() { Key = "delais.thresholdsDetail", Step = "delais", Type = "textarea", Required = true, MaxLength = 1000, Label = "Lesquels, et quelle valeur proposez-vous ?", ShowIf = [When("delais.thresholdsRealistic", No)] },

            // ── Ergonomie ──
            new() { Key = "ergonomie.ease", Step = "ergonomie", Type = "single", Required = true, Options = Scale, Label = "SIGAO est-il facile à utiliser ?", ShowIf = [HasUsedSigao] },
            new()
            {
                Key = "ergonomie.hardScreens", Step = "ergonomie", Type = "multi", Label = "Quels écrans vous semblent les plus difficiles ?", ShowIf = [HasUsedSigao],
                Options =
                [
                    new("CONNEXION", "Connexion"),
                    new("TABLEAU_BORD", "Tableau de bord"),
                    new("LISTE_AO", "Liste des appels d’offres"),
                    new("FICHE", "Fiche du dossier"),
                    new("ACTION", "Onglet Action"),
                    new("DOCUMENTS", "Documents"),
                    new("RAPPORTS", "Rapports"),
                    new("ALERTES", "Alertes et notifications"),
                ],
            },
            new() { Key = "ergonomie.expectations", Step = "ergonomie", Type = "textarea", MaxLength = 2000, Label = "Qu’attendez-vous d’abord d’un outil comme SIGAO ?", ShowIf = [When("profil.usage", "JAMAIS")] },

            // ── Remarques finales ──
            new() { Key = FinalCommentKey, Step = "final", Type = "textarea", MaxLength = 4000, Label = "Avez-vous d’autres remarques ?" },
            new() { Key = MayContactKey, Step = "final", Type = "single", Required = true, Options = YesNo, Label = "Acceptez-vous d’être recontacté(e) pour préciser vos réponses ?", Hint = "Avec l’adresse e-mail de votre compte SIGAO." },
        ];

        public static readonly IReadOnlyDictionary<string, Question> ByKey = Questions.ToDictionary(q => q.Key);

        /// <summary>Limits of the fields of a reported point.</summary>
        public static class ItemLimits
        {
            public const int Title = 150, CurrentSituation = 2000, ExpectedBehaviour = 2000, ImpactDetail = 1000, Example = 1000;
        }

        /// <summary>The service a role answers for by default (the participant can change it).</summary>
        public static string DefaultServiceFor(string? role) =>
            ServiceOptions.Any(o => o.Value == role) && role != Other ? role! : Other;
    }
}
