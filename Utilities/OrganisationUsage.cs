using Microsoft.EntityFrameworkCore;
using sigao.api.Data;

namespace sigao.api.Utilities
{
    /// <summary>
    /// Whether a direction or division is still in use. Deleting one used to null the references of its divisions and
    /// users (DeleteBehavior.SetNull) and leave dossiers, projects-cadres and access rows pointing at nothing (no FK),
    /// which drops them out of every scope. Now a delete is refused (409) while anything refers to it.
    /// </summary>
    public static class OrganisationUsage
    {
        public static async Task<string?> DirectionInUseAsync(AppDbContext db, string id)
        {
            var parts = new List<string>();
            Add(parts, await db.Divisions.CountAsync(d => d.DirectionId == id), "division");
            Add(parts, await db.Users.CountAsync(u => u.DirectionId == id), "utilisateur");
            Add(parts, await db.Projects.CountAsync(p => p.DirectionId == id), "appel d'offres");
            Add(parts, await db.UserProjectAccess.CountAsync(a => a.DirectionId == id), "droit d'accès");
            return Refusal("Cette direction", parts);
        }

        public static async Task<string?> DivisionInUseAsync(AppDbContext db, string id)
        {
            var parts = new List<string>();
            Add(parts, await db.Users.CountAsync(u => u.DivisionId == id), "utilisateur");
            Add(parts, await db.Projects.CountAsync(p => p.DivisionId == id), "appel d'offres");
            Add(parts, await db.ProjectMasters.CountAsync(m => m.DivisionId == id), "projet");
            Add(parts, await db.UserProjectAccess.CountAsync(a => a.DivisionId == id), "droit d'accès");
            return Refusal("Cette division", parts);
        }

        private static readonly Dictionary<string, string> Plurals = new()
        {
            ["appel d'offres"] = "appels d'offres",
            ["droit d'accès"] = "droits d'accès",
        };

        private static void Add(List<string> parts, int count, string noun)
        {
            if (count == 0) return;
            parts.Add($"{count} {(count > 1 ? Plurals.GetValueOrDefault(noun, noun + "s") : noun)}");
        }

        private static string? Refusal(string what, List<string> parts) =>
            parts.Count == 0 ? null : $"{what} est encore utilisée ({string.Join(", ", parts)}) : réaffectez-les avant de la supprimer.";
    }
}
