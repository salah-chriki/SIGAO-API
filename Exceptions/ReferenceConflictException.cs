namespace sigao.api.Exceptions
{
    /// <summary>
    /// A DAO or market reference that another dossier already uses (audit R17). Answered with 409 Conflict.
    /// </summary>
    public class ReferenceConflictException : InvalidOperationException
    {
        public ReferenceConflictException(string message) : base(message) { }
    }
}
