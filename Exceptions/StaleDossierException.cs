namespace sigao.api.Exceptions
{
    /// <summary>
    /// A write made from a copy of the dossier that is no longer the stored one: someone else saved it in between,
    /// or the same request was sent twice. Answered with 409 Conflict and the code STALE_DOSSIER; nothing is written.
    /// </summary>
    public class StaleDossierException : Exception
    {
        public const string Code = "STALE_DOSSIER";

        public StaleDossierException()
            : base("Ce dossier a été modifié entre-temps par un autre utilisateur. Rechargez-le pour voir son état actuel, puis refaites votre action si elle est toujours nécessaire.")
        {
        }
    }
}
