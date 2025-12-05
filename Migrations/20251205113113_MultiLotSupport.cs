using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sigao.api.Migrations
{
    /// <inheritdoc />
    public partial class MultiLotSupport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Add new columns to existing tables first
            migrationBuilder.AddColumn<string>(
                name: "Stage",
                table: "ProjectDaos",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "ELABORATION"); // Default value to avoid nulls

            // 2. Create new tables
            migrationBuilder.CreateTable(
                name: "Markets",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Stage = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Markets", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DaoLots",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LotNumber = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EstimatedBudget = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    AwardedBidId = table.Column<int>(type: "int", nullable: true),
                    MarketId = table.Column<string>(type: "nvarchar(450)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DaoLots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DaoLots_Markets_MarketId",
                        column: x => x.MarketId,
                        principalTable: "Markets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "MarketContracts",
                columns: table => new
                {
                    MarketId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SignedByST = table.Column<bool>(type: "bit", nullable: false),
                    BudgetApproved = table.Column<bool>(type: "bit", nullable: true),
                    MarketApproved = table.Column<bool>(type: "bit", nullable: true),
                    MarketVisa = table.Column<bool>(type: "bit", nullable: true),
                    ApprovalNotified = table.Column<bool>(type: "bit", nullable: true),
                    PrestataireSigned = table.Column<bool>(type: "bit", nullable: true),
                    FinalGuaranteeUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ServiceOrderUrl = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarketContracts", x => x.MarketId);
                    table.ForeignKey(
                        name: "FK_MarketContracts_Markets_MarketId",
                        column: x => x.MarketId,
                        principalTable: "Markets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LotBids",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LotId = table.Column<int>(type: "int", nullable: false),
                    CompanyName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TaxId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    ExecutionTimeframe = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SubmissionDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Observations = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LotBids", x => new { x.LotId, x.Id });
                    table.ForeignKey(
                        name: "FK_LotBids_DaoLots_LotId",
                        column: x => x.LotId,
                        principalTable: "DaoLots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DaoLots_MarketId",
                table: "DaoLots",
                column: "MarketId");

            // 3. DATA MIGRATION SCRIPTS
            
            // 3.1 Migrate Stage from Projects to ProjectDaos
            migrationBuilder.Sql(
                @"UPDATE pd
                  SET pd.Stage = p.Stage
                  FROM ProjectDaos pd
                  INNER JOIN Projects p ON pd.ProjectId = p.Id");

            // 3.2 Create default Lot '01' for each existing Project
            // We use the Project's DAO EstimatedBudget for the Lot's budget
            migrationBuilder.Sql(
                @"INSERT INTO DaoLots (ProjectId, LotNumber, Title, Description, EstimatedBudget)
                  SELECT 
                    p.Id, 
                    '01', 
                    'Lot Unique', 
                    'Lot unique du projet ' + p.Name, 
                    pd.EstimatedBudget
                  FROM Projects p
                  INNER JOIN ProjectDaos pd ON p.Id = pd.ProjectId");

            // 3.3 Migrate Bids from ProjectBids to LotBids
            // We link them to the newly created 'Lot 01' of the corresponding project
            // Note: We need to handle Identity Insert if we want to preserve IDs, or let it auto-generate.
            // Here we let it auto-generate new IDs but map them correctly.
            migrationBuilder.Sql(
                @"INSERT INTO LotBids (LotId, CompanyName, TaxId, Amount, ExecutionTimeframe, SubmissionDate, Observations)
                  SELECT 
                    l.Id, 
                    pb.CompanyName, 
                    pb.TaxId, 
                    pb.Amount, 
                    pb.ExecutionTimeframe, 
                    pb.SubmissionDate, 
                    pb.Observations
                  FROM ProjectBids pb
                  INNER JOIN DaoLots l ON pb.ProjectId = l.ProjectId");

            // 3.4 Migrate Contracts to Markets
            // For each ProjectContract, we create a Market
            migrationBuilder.Sql(
                @"INSERT INTO Markets (Id, Reference, Stage, CreatedAt, UpdatedAt)
                  SELECT 
                    NEWID(), -- Generate new GUID for Market ID
                    'MKT-' + p.Id, -- Temporary reference
                    'CONTRACTING', -- Default stage
                    GETDATE(),
                    GETDATE()
                  FROM ProjectContracts pc
                  INNER JOIN Projects p ON pc.ProjectId = p.Id");

            // 3.5 Migrate Contract Details to MarketContracts
            // We link to the Market we just created (using the reference trick or a temp table would be safer, 
            // but for simplicity assuming 1-to-1 mapping via ProjectId logic if we could. 
            // Since we generated random IDs, we need a way to link back.
            // Let's use a more robust approach with a temporary table variable or direct join if possible.
            // SQL Server allows INSERT INTO ... OUTPUT ... but that's complex in migration builder.
            // Alternative: Use the ProjectId as part of the MarketId if it was a GUID, but MarketId is string.
            // Let's use a deterministic ID generation or a cursor-based approach. 
            // SIMPLER: Use the ProjectId as the MarketId (if they are compatible types/lengths). 
            // ProjectId is string, MarketId is string. Let's try to reuse ProjectId for MarketId to simplify migration linkage.
            
            // RE-DO 3.4: Use ProjectId as MarketId for easy migration
             migrationBuilder.Sql(
                @"DELETE FROM Markets"); // Clear previous attempt

             migrationBuilder.Sql(
                @"INSERT INTO Markets (Id, Reference, Stage, CreatedAt, UpdatedAt)
                  SELECT 
                    pc.ProjectId, -- Reuse ProjectId as MarketId for 1-to-1 migration
                    'MKT-' + pc.ProjectId, 
                    'CONTRACTING',
                    GETDATE(),
                    GETDATE()
                  FROM ProjectContracts pc");

            // 3.6 Migrate Contract Content
            migrationBuilder.Sql(
                @"INSERT INTO MarketContracts (MarketId, Content, SignedByST, BudgetApproved, MarketApproved, MarketVisa, ApprovalNotified, PrestataireSigned, FinalGuaranteeUrl, ServiceOrderUrl)
                  SELECT 
                    pc.ProjectId, -- Matches the MarketId we just created
                    pc.Content, 
                    pc.SignedByST, 
                    pc.BudgetApproved, 
                    pc.MarketApproved, 
                    pc.MarketVisa, 
                    pc.ApprovalNotified, 
                    pc.PrestataireSigned, 
                    pc.FinalGuaranteeUrl, 
                    pc.ServiceOrderUrl
                  FROM ProjectContracts pc");

            // 3.7 Link Lots to Markets if a contract exists
            // If a project has a contract, its 'Lot 01' should be linked to that Market
            migrationBuilder.Sql(
                @"UPDATE l
                  SET l.MarketId = m.Id
                  FROM DaoLots l
                  INNER JOIN Markets m ON l.ProjectId = m.Id");

            // 4. Drop old tables and columns (NOW SAFE)
            migrationBuilder.DropTable(
                name: "ProjectBids");

            migrationBuilder.DropTable(
                name: "ProjectContracts");

            migrationBuilder.DropColumn(
                name: "AwardedBidId",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "Stage",
                table: "Projects");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LotBids");

            migrationBuilder.DropTable(
                name: "MarketContracts");

            migrationBuilder.DropTable(
                name: "DaoLots");

            migrationBuilder.DropTable(
                name: "Markets");

            migrationBuilder.DropColumn(
                name: "Stage",
                table: "ProjectDaos");

            migrationBuilder.AddColumn<int>(
                name: "AwardedBidId",
                table: "Projects",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Stage",
                table: "Projects",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "ProjectBids",
                columns: table => new
                {
                    ProjectId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Amount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    CompanyName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ExecutionTimeframe = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Observations = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SubmissionDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TaxId = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectBids", x => new { x.ProjectId, x.Id });
                    table.ForeignKey(
                        name: "FK_ProjectBids_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProjectContracts",
                columns: table => new
                {
                    ProjectId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ApprovalNotified = table.Column<bool>(type: "bit", nullable: true),
                    BudgetApproved = table.Column<bool>(type: "bit", nullable: true),
                    Content = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FinalGuaranteeUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MarketApproved = table.Column<bool>(type: "bit", nullable: true),
                    MarketVisa = table.Column<bool>(type: "bit", nullable: true),
                    PrestataireSigned = table.Column<bool>(type: "bit", nullable: true),
                    ServiceOrderUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SignedByST = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectContracts", x => x.ProjectId);
                    table.ForeignKey(
                        name: "FK_ProjectContracts_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }
    }
}
