namespace sigao.api.DTOs
{
    /// <summary>
    /// Information about document categories for frontend consumption
    /// </summary>
    public class DocumentCategoryInfo
    {
        /// <summary>
        /// Enum value as string
        /// </summary>
        public string Value { get; set; } = string.Empty;

        /// <summary>
        /// Human-readable label for the category
        /// </summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>
        /// Description of what documents belong in this category
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Display order for UI sorting
        /// </summary>
        public int Order { get; set; }
    }

    /// <summary>
    /// Response model for document categories endpoint
    /// </summary>
    public class DocumentCategoriesResponse
    {
        /// <summary>
        /// List of available document categories
        /// </summary>
        public IEnumerable<DocumentCategoryInfo> Categories { get; set; } = new List<DocumentCategoryInfo>();
    }
}
