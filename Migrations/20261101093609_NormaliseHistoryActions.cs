using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sigao.api.Migrations
{
    /// <summary>
    /// Data only (audit R9): history actions that some screens wrote as French sentences become the codes the
    /// frontend now writes (HISTORY_ACTIONS in SIGAO-3/src/lib/organization.ts). The sentence is kept in Details
    /// when Details was empty, so nothing shown to users is lost. SOR and TP payment rejections, which shared one
    /// sentence, are told apart by the author's role.
    /// </summary>
    public partial class NormaliseHistoryActions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Sentence moves to Details (when empty), then the action becomes a code
            void Recode(string pattern, string code) => migrationBuilder.Sql($@"
UPDATE ProjectHistories
SET Details = CASE WHEN Details IS NULL OR Details = N'' THEN Action ELSE Details END,
    Action = N'{code}'
WHERE Action LIKE N'{pattern}';");

            Recode("Engagement budgétaire approuvé%", "BUDGET_APPROVED");
            Recode("Engagement budgétaire rejeté%", "BUDGET_REJECTED");
            Recode("Le marché du lot % a été attribué à %", "LOT_AWARDED");
            Recode("Le lot n°% a été déclaré infructueux%", "LOT_UNSUCCESSFUL");
            Recode("Dossier de paiement validé et transmis au TP%", "PAYMENT_FILE_VALIDATED_SOR");
            Recode("Paiement validé et signé%", "PAYMENT_VALIDATED_TP");
            Recode("Commentaire SB ajouté%", "SB_COMMENT_ADDED");

            // "Passage à la contractualisation. N marché(s) créé(s)." keeps only the count in Details
            migrationBuilder.Sql(@"
UPDATE ProjectHistories
SET Details = CASE WHEN Details IS NULL OR Details = N''
                   THEN LTRIM(REPLACE(Action, N'Passage à la contractualisation.', N''))
                   ELSE Details END,
    Action = N'PASS_TO_CONTRACTING'
WHERE Action LIKE N'Passage à la contractualisation%';");

            // One sentence for two different rejections: the author's role decides
            migrationBuilder.Sql(@"
UPDATE h
SET Action = CASE u.Role WHEN N'SOR' THEN N'PAYMENT_FILE_REJECTED_SOR'
                         WHEN N'TP'  THEN N'PAYMENT_REJECTED_TP'
                         ELSE h.Action END
FROM ProjectHistories h
JOIN Users u ON u.Id = h.UserId
WHERE h.Action LIKE N'Dossier de paiement rejeté%' AND u.Role IN (N'SOR', N'TP');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Irreversible by design: the original sentences are kept in Details, the codes are what readers expect.
        }
    }
}
