using sigao.api.Models;

namespace sigao.api.Utilities
{
    // The account states the /users page filters on and shows. A user can be in several at once (locked and asked to
    // change their password); Of gives the one shown, the most blocking first.
    public static class AccountStatus
    {
        public const string Active = "active";        // can sign in
        public const string Inactive = "inactive";    // deactivated by an administrator
        public const string Locked = "locked";        // too many failed sign-ins, until LockedUntil
        public const string MustChangePassword = "password"; // must choose a new password at the next sign-in
        public const string NeverSignedIn = "never";  // has never signed in

        public static bool Is(User user, string status, DateTime now) => status switch
        {
            Active => user.IsActive && !(user.LockedUntil > now),
            Inactive => !user.IsActive,
            Locked => user.LockedUntil > now,
            MustChangePassword => user.ForcePasswordChange,
            NeverSignedIn => user.LastLoginAt == null,
            _ => false,
        };

        public static string Of(User user, DateTime now) =>
            !user.IsActive ? Inactive
            : user.LockedUntil > now ? Locked
            : user.ForcePasswordChange ? MustChangePassword
            : user.LastLoginAt == null ? NeverSignedIn
            : Active;
    }
}
