using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sigao.api.Migrations
{
    /// <inheritdoc />
    public partial class UpdateDocumentsTableSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Update existing Documents table to match current model
            
            // Drop existing indexes that will be replaced
            migrationBuilder.DropIndex(
                name: "IX_Documents_DocumentableType",
                table: "Documents");
                
            migrationBuilder.DropIndex(
                name: "IX_Documents_Polymorphic",
                table: "Documents");

            // Convert Category column from nvarchar to int (enum)
            // First, add a temporary column for the new int values
            migrationBuilder.AddColumn<int>(
                name: "CategoryTemp",
                table: "Documents",
                type: "int",
                nullable: false,
                defaultValue: 6); // Default to 'Autre' (Other)

            // Update the temporary column with mapped enum values
            migrationBuilder.Sql(@"
                UPDATE Documents 
                SET CategoryTemp = CASE 
                    WHEN Category = 'DossierAppelOffres' THEN 0
                    WHEN Category = 'CahierClausesTechniquesParticulieres' THEN 1
                    WHEN Category = 'ReglementConsultation' THEN 2
                    WHEN Category = 'PlansTechniques' THEN 3
                    WHEN Category = 'SpecificationsFonctionnelles' THEN 4
                    WHEN Category = 'Contrat' THEN 5
                    ELSE 6 -- Autre (Other)
                END");

            // Drop the old Category column
            migrationBuilder.DropColumn(
                name: "Category",
                table: "Documents");

            // Rename the temporary column to Category
            migrationBuilder.RenameColumn(
                name: "CategoryTemp",
                table: "Documents",
                newName: "Category");

            // Alter Name column to remove length constraint
            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Documents",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(255)",
                oldMaxLength: 255);

            // Alter Url column to remove length constraint
            migrationBuilder.AlterColumn<string>(
                name: "Url",
                table: "Documents",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500);

            // Alter DocumentableId column to match expected type
            migrationBuilder.AlterColumn<string>(
                name: "DocumentableId",
                table: "Documents",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(36)",
                oldMaxLength: 36);

            // Alter DocumentableType column to match expected type
            migrationBuilder.AlterColumn<string>(
                name: "DocumentableType",
                table: "Documents",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            // Add Type column if it doesn't exist (it should exist based on schema)
            // This is handled by the model configuration

            // Create the composite index as specified in the task requirements
            migrationBuilder.CreateIndex(
                name: "IX_Documents_DocumentableId_DocumentableType",
                table: "Documents",
                columns: new[] { "DocumentableId", "DocumentableType" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Rollback changes to Documents table
            
            // Drop the new composite index
            migrationBuilder.DropIndex(
                name: "IX_Documents_DocumentableId_DocumentableType",
                table: "Documents");

            // Revert Category column back to nvarchar
            // Add temporary string column
            migrationBuilder.AddColumn<string>(
                name: "CategoryTemp",
                table: "Documents",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "Autre");

            // Convert int values back to string values
            migrationBuilder.Sql(@"
                UPDATE Documents 
                SET CategoryTemp = CASE 
                    WHEN Category = 0 THEN 'DossierAppelOffres'
                    WHEN Category = 1 THEN 'CahierClausesTechniquesParticulieres'
                    WHEN Category = 2 THEN 'ReglementConsultation'
                    WHEN Category = 3 THEN 'PlansTechniques'
                    WHEN Category = 4 THEN 'SpecificationsFonctionnelles'
                    WHEN Category = 5 THEN 'Contrat'
                    ELSE 'Autre'
                END");

            // Drop the int Category column
            migrationBuilder.DropColumn(
                name: "Category",
                table: "Documents");

            // Rename the temporary column to Category
            migrationBuilder.RenameColumn(
                name: "CategoryTemp",
                table: "Documents",
                newName: "Category");

            // Revert Name column back to constrained length
            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Documents",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            // Revert Url column back to constrained length
            migrationBuilder.AlterColumn<string>(
                name: "Url",
                table: "Documents",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            // Revert DocumentableId column back to original type
            migrationBuilder.AlterColumn<string>(
                name: "DocumentableId",
                table: "Documents",
                type: "nvarchar(36)",
                maxLength: 36,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            // Revert DocumentableType column back to original type
            migrationBuilder.AlterColumn<string>(
                name: "DocumentableType",
                table: "Documents",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            // Recreate original indexes
            migrationBuilder.CreateIndex(
                name: "IX_Documents_DocumentableType",
                table: "Documents",
                column: "DocumentableType");
                
            migrationBuilder.CreateIndex(
                name: "IX_Documents_Polymorphic",
                table: "Documents",
                columns: new[] { "DocumentableId", "DocumentableType" });
        }
    }
}
