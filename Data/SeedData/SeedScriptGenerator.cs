using System.Globalization;
using System.Text;

namespace sigao.api.Data.SeedData
{
    /// <summary>
    /// Generates SQL scripts from CSV seed data files for production deployments.
    /// Run with: dotnet run -- --generate-seed-sql
    /// </summary>
    public static class SeedScriptGenerator
    {
        private const string SeedDataFolder = "Data/SeedData";
        private const string DirectionsCsvFile = "directions.csv";
        private const string DivisionsCsvFile = "divisions.csv";
        private const string OutputFile = "seed_data.sql";

        public static async Task GenerateSqlScriptAsync(ILogger logger)
        {
            var sb = new StringBuilder();
            var timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

            sb.AppendLine("-- =====================================================");
            sb.AppendLine($"-- SIGAO Seed Data Script");
            sb.AppendLine(CultureInfo.InvariantCulture, $"-- Generated: {timestamp}");
            sb.AppendLine("-- This script uses MERGE (upsert) to insert or update");
            sb.AppendLine("-- =====================================================");
            sb.AppendLine();
            sb.AppendLine("SET XACT_ABORT ON;");
            sb.AppendLine("BEGIN TRANSACTION;");
            sb.AppendLine();

            // Generate Directions SQL
            await GenerateDirectionsSqlAsync(sb, logger);

            // Generate Divisions SQL
            await GenerateDivisionsSqlAsync(sb, logger);

            sb.AppendLine("COMMIT TRANSACTION;");
            sb.AppendLine("PRINT 'Seed data applied successfully';");

            // Write to file
            var outputPath = Path.Combine(Directory.GetCurrentDirectory(), SeedDataFolder, OutputFile);
            await File.WriteAllTextAsync(outputPath, sb.ToString());

            logger.LogInformation("SQL seed script generated at: {OutputPath}", outputPath);
        }

        private static async Task GenerateDirectionsSqlAsync(StringBuilder sb, ILogger logger)
        {
            var csvPath = Path.Combine(Directory.GetCurrentDirectory(), SeedDataFolder, DirectionsCsvFile);

            if (!File.Exists(csvPath))
            {
                logger.LogWarning("Directions CSV not found at: {CsvPath}", csvPath);
                return;
            }

            var lines = await File.ReadAllLinesAsync(csvPath);

            if (lines.Length < 2)
            {
                logger.LogWarning("Directions CSV is empty");
                return;
            }

            sb.AppendLine("-- =====================================================");
            sb.AppendLine("-- DIRECTIONS");
            sb.AppendLine("-- =====================================================");
            sb.AppendLine();

            // Skip header row
            for (int i = 1; i < lines.Length; i++)
            {
                var line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;

                var values = ParseCsvLine(line);
                if (values.Length < 3) continue;

                var id = EscapeSqlString(values[0].Trim());
                var name = EscapeSqlString(values[1].Trim());
                var abbreviation = EscapeSqlString(values[2].Trim());
                var type = values.Length > 3 ? EscapeSqlString(values[3].Trim()) : "NULL";
                var typeValue = type == "NULL" ? "NULL" : $"N'{type}'";

                sb.AppendLine(CultureInfo.InvariantCulture, $@"MERGE INTO [Directions] AS target
                    USING (SELECT N'{id}' AS Id) AS source
                    ON target.Id = source.Id
                    WHEN MATCHED THEN
                        UPDATE SET 
                            Name = N'{name}',
                            Abbreviation = N'{abbreviation}',
                            Type = {typeValue},
                            UpdatedAt = GETUTCDATE()
                    WHEN NOT MATCHED THEN
                        INSERT (Id, Name, Abbreviation, Type, CreatedAt, UpdatedAt)
                        VALUES (N'{id}', N'{name}', N'{abbreviation}', {typeValue}, GETUTCDATE(), GETUTCDATE());
                    ");
            }

            logger.LogInformation("Generated SQL for {Count} directions", lines.Length - 1);
        }

        private static async Task GenerateDivisionsSqlAsync(StringBuilder sb, ILogger logger)
        {
            var csvPath = Path.Combine(Directory.GetCurrentDirectory(), SeedDataFolder, DivisionsCsvFile);

            if (!File.Exists(csvPath))
            {
                logger.LogWarning("Divisions CSV not found at: {CsvPath}", csvPath);
                return;
            }

            var lines = await File.ReadAllLinesAsync(csvPath);

            if (lines.Length < 2)
            {
                logger.LogWarning("Divisions CSV is empty");
                return;
            }

            sb.AppendLine("-- =====================================================");
            sb.AppendLine("-- DIVISIONS");
            sb.AppendLine("-- =====================================================");
            sb.AppendLine();

            // Skip header row
            for (int i = 1; i < lines.Length; i++)
            {
                var line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;

                var values = ParseCsvLine(line);
                if (values.Length < 3) continue;

                var id = EscapeSqlString(values[0].Trim());
                var name = EscapeSqlString(values[1].Trim());
                var abbreviation = EscapeSqlString(values[2].Trim());

                var directionId = values.Length > 3 && !string.IsNullOrWhiteSpace(values[3])
                    ? $"N'{EscapeSqlString(values[3].Trim())}'"
                    : "NULL";

                var type = values.Length > 4 && !string.IsNullOrWhiteSpace(values[4])
                    ? $"N'{EscapeSqlString(values[4].Trim())}'"
                    : "NULL";

                sb.AppendLine(CultureInfo.InvariantCulture, $@"MERGE INTO [Divisions] AS target
                    USING (SELECT N'{id}' AS Id) AS source
                    ON target.Id = source.Id
                    WHEN MATCHED THEN
                        UPDATE SET 
                            Name = N'{name}',
                            Abbreviation = N'{abbreviation}',
                            DirectionId = {directionId},
                            Type = {type},
                            UpdatedAt = GETUTCDATE()
                    WHEN NOT MATCHED THEN
                        INSERT (Id, Name, Abbreviation, DirectionId, Type, CreatedAt, UpdatedAt)
                        VALUES (N'{id}', N'{name}', N'{abbreviation}', {directionId}, {type}, GETUTCDATE(), GETUTCDATE());
                    ");
            }

            logger.LogInformation("Generated SQL for {Count} divisions", lines.Length - 1);
        }

        private static string EscapeSqlString(string value)
        {
            return value.Replace("'", "''");
        }

        private static string[] ParseCsvLine(string line)
        {
            var result = new List<string>();
            var currentValue = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        currentValue.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                }
                else if (c == ',' && !inQuotes)
                {
                    result.Add(currentValue.ToString());
                    currentValue.Clear();
                }
                else
                {
                    currentValue.Append(c);
                }
            }

            result.Add(currentValue.ToString());
            return [.. result];
        }
    }
}
