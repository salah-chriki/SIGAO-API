namespace sigao.api.DTOs
{
    public class ReferenceCheckDto
    {
        public bool Available { get; set; }
        // Title of the DAO already using the reference (or "un autre marché")
        public string? UsedBy { get; set; }
    }
}
