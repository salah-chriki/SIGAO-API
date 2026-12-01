using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using sigao.api.Data;

#nullable disable

namespace sigao.api.Migrations
{
    /// <summary>
    /// The SM's review stage is called « Examen SM » in the code too (2026-11-17): VALIDATION_SM becomes EXAMEN_SM in
    /// every column that stores a stage. Data only, no schema change. Audit-log payloads and frozen archive manifests are
    /// records of the past and keep the old value. Written by hand; the model snapshot is unchanged.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261117120000_ExamenSmStage")]
    public partial class ExamenSmStage : Migration
    {
        private static readonly (string Table, string Column)[] StageColumns =
        [
            ("Daos", "Stage"),
            ("DocumentConsultations", "Stage"),
            ("ProjectHistories", "Stage"),
            ("DocumentReviews", "Stage"),
            ("ReviewFindings", "Stage"),
            ("DossierArchives", "FrozenFromStage"),
            ("DossierArchives", "FrozenToStage"),
            ("FeedbackItems", "Stage"),
            ("FeedbackItems", "ReviewStage"),
            ("StageThresholds", "Stage"),
            ("StageTransitions", "FromStage"),
            ("StageTransitions", "ToStage"),
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) => Rename(migrationBuilder, "VALIDATION_SM", "EXAMEN_SM");

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) => Rename(migrationBuilder, "EXAMEN_SM", "VALIDATION_SM");

        private static void Rename(MigrationBuilder migrationBuilder, string from, string to)
        {
            // one threshold per stage (unique index): a row saved under the new name meanwhile gives way to the old one
            migrationBuilder.Sql($"DELETE FROM [StageThresholds] WHERE [Stage] = N'{to}' AND EXISTS (SELECT 1 FROM [StageThresholds] WHERE [Stage] = N'{from}');");
            foreach (var (table, column) in StageColumns)
                migrationBuilder.Sql($"UPDATE [{table}] SET [{column}] = N'{to}' WHERE [{column}] = N'{from}';");
        }
    }
}
