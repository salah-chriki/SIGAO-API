using sigao.api.Models;

namespace sigao.api.Utilities
{
    public static class DocumentCategoryValidator
    {
        /// <summary>
        /// Validates and normalizes a document category string
        /// </summary>
        /// <param name="categoryString">The category string to validate</param>
        /// <param name="category">The parsed category if valid</param>
        /// <returns>True if valid, false otherwise</returns>
        public static bool TryParseCategory(string? categoryString, out DocumentCategory category)
        {
            category = default;
            
            if (string.IsNullOrWhiteSpace(categoryString))
            {
                return false;
            }
            
            // Normalize the string (trim whitespace, handle common issues)
            var normalized = categoryString.Trim();
            
            // Handle case where client sends JSON array string instead of plain string
            if (normalized.StartsWith("[") && normalized.EndsWith("]"))
            {
                try
                {
                    // Try to parse as JSON array and get first element
                    var jsonArray = System.Text.Json.JsonSerializer.Deserialize<string[]>(normalized);
                    if (jsonArray != null && jsonArray.Length > 0)
                    {
                        normalized = jsonArray[0].Trim();
                    }
                    else
                    {
                        return false;
                    }
                }
                catch
                {
                    // If JSON parsing fails, continue with original string
                }
            }
            
            // Try direct enum parsing first (case-insensitive)
            // But only if it's not a numeric value (to avoid parsing integers as enum values)
            if (!int.TryParse(normalized, out _) && Enum.TryParse<DocumentCategory>(normalized, true, out category))
            {
                // Double-check that the parsed value is actually defined in the enum
                if (Enum.IsDefined(typeof(DocumentCategory), category))
                {
                    return true;
                }
            }
            
            // Try with common variations and mappings
            var mappings = new Dictionary<string, DocumentCategory>(StringComparer.OrdinalIgnoreCase)
            {
                { "autre", DocumentCategory.Autre },
                { "other", DocumentCategory.Autre },
                { "dossier appel offres", DocumentCategory.DossierAppelOffres },
                { "dossierappeloffres", DocumentCategory.DossierAppelOffres },
                { "cahier clauses techniques particulieres", DocumentCategory.CahierClausesTechniquesParticulieres },
                { "cahierclausestechniquesparticulieres", DocumentCategory.CahierClausesTechniquesParticulieres },
                { "reglement consultation", DocumentCategory.ReglementConsultation },
                { "reglementconsultation", DocumentCategory.ReglementConsultation },
                { "plans techniques", DocumentCategory.PlansTechniques },
                { "planstechniques", DocumentCategory.PlansTechniques },
                { "specifications fonctionnelles", DocumentCategory.SpecificationsFonctionnelles },
                { "specificationsfronctionnelles", DocumentCategory.SpecificationsFonctionnelles },
                { "contrat", DocumentCategory.Contrat },
                { "contract", DocumentCategory.Contrat }
            };
            
            if (mappings.TryGetValue(normalized, out category))
            {
                return true;
            }
            
            return false;
        }
        
        /// <summary>
        /// Gets all valid category names for error messages
        /// </summary>
        /// <returns>Array of valid category names</returns>
        public static string[] GetValidCategoryNames()
        {
            return Enum.GetNames<DocumentCategory>();
        }
        
        /// <summary>
        /// Validates an array of category strings
        /// </summary>
        /// <param name="categories">Array of category strings</param>
        /// <param name="validationErrors">List to collect validation errors</param>
        /// <returns>True if all categories are valid</returns>
        public static bool ValidateCategoryArray(string[]? categories, out List<string> validationErrors)
        {
            validationErrors = new List<string>();
            
            if (categories == null || categories.Length == 0)
            {
                return true; // Empty array is valid
            }
            
            for (int i = 0; i < categories.Length; i++)
            {
                if (!TryParseCategory(categories[i], out _))
                {
                    var validCategories = string.Join(", ", GetValidCategoryNames());
                    validationErrors.Add($"Invalid document category '{categories[i]}' at index {i}. Valid categories: {validCategories}");
                }
            }
            
            return validationErrors.Count == 0;
        }
    }
}