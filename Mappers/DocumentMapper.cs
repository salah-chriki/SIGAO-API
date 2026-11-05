using sigao.api.DTOs;

namespace sigao.api.Mappers
{
    /// <summary>
    /// Mapper for converting between Document entities and DTOs
    /// </summary>
    public static class DocumentMapper
    {
        /// <summary>
        /// Maps a Document entity to a DocumentDto
        /// </summary>
        /// <param name="document">The document entity to map</param>
        /// <returns>The mapped DocumentDto</returns>
        public static DocumentDto ToDto(Document document)
        {
            if (document == null)
                throw new ArgumentNullException(nameof(document));

            return new DocumentDto
            {
                Id = document.Id,
                Name = document.Name,
                Url = document.Url,
                Size = document.Size,
                Category = document.Category,
                Type = document.Type,
                DocumentableId = document.DocumentableId,
                DocumentableType = document.DocumentableType,
                CreatedAt = document.CreatedAt,
                UpdatedAt = document.UpdatedAt,
                Description = document.Description,
                UploadedBy = document.UploadedBy,
                UploadedByUser = null, // never sent whole; see UploaderName / UploaderActive
                FileVersion = document.FileVersion,
                UploaderName = document.UploadedByUser?.FullName,
                UploaderActive = document.UploadedByUser?.IsActive
            };
        }

        /// <summary>
        /// Maps a collection of Document entities to DocumentDtos
        /// </summary>
        /// <param name="documents">The document entities to map</param>
        /// <returns>The mapped DocumentDtos</returns>
        public static IEnumerable<DocumentDto> ToDtos(IEnumerable<Document> documents)
        {
            if (documents == null)
                throw new ArgumentNullException(nameof(documents));

            return documents.Select(ToDto);
        }

        /// <summary>
        /// Maps a DocumentDto to a Document entity
        /// </summary>
        /// <param name="dto">The DocumentDto to map</param>
        /// <returns>The mapped Document entity</returns>
        public static Document ToEntity(DocumentDto dto)
        {
            if (dto == null)
                throw new ArgumentNullException(nameof(dto));

            return new Document
            {
                Id = dto.Id,
                Name = dto.Name,
                Url = dto.Url,
                Size = dto.Size,
                Category = dto.Category,
                Type = dto.Type,
                DocumentableId = dto.DocumentableId,
                DocumentableType = dto.DocumentableType,
                CreatedAt = dto.CreatedAt,
                UpdatedAt = dto.UpdatedAt,
                Description = dto.Description,
                UploadedBy = dto.UploadedBy
                // Note: UploadedByUser is a navigation property and should not be set directly
            };
        }
    }
}
