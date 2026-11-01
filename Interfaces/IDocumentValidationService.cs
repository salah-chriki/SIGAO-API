using sigao.api.Models;
using sigao.api.Services;

namespace sigao.api.Interfaces
{
    public interface IDocumentValidationService
    {
        /// <summary>
        /// Validates that the DocumentableType is a valid entity type
        /// </summary>
        /// <param name="documentableType">The entity type to validate</param>
        /// <returns>True if valid, false otherwise</returns>
        bool IsValidDocumentableType(string documentableType);

        /// <summary>
        /// Validates that the DocumentableId references an existing entity of the specified type
        /// </summary>
        /// <param name="documentableId">The entity ID to validate</param>
        /// <param name="documentableType">The entity type</param>
        /// <returns>True if the entity exists, false otherwise</returns>
        Task<bool> DocumentableEntityExistsAsync(string documentableId, string documentableType);

        /// <summary>
        /// Validates a document before creation or update
        /// </summary>
        /// <param name="document">The document to validate</param>
        /// <returns>Validation result with any errors</returns>
        Task<DocumentValidationResult> ValidateDocumentAsync(Document document);

        /// <summary>
        /// Gets all valid documentable types
        /// </summary>
        /// <returns>Collection of valid entity type names</returns>
        IEnumerable<string> GetValidDocumentableTypes();
    }
}
