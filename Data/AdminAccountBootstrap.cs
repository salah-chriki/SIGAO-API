using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using sigao.api.Interfaces;
using sigao.api.Models;

namespace sigao.api.Data
{
    /// <summary>
    /// The `--create-admin` command: the first Admin account of a new database, which has no user and therefore no one
    /// who could create one through the application. The password is generated, printed once on the console (never
    /// logged) and must be changed at the first sign-in. The command refuses an address that already has an account
    /// and a database whose schema is not current (run --migrate first).
    /// </summary>
    public static class AdminAccountBootstrap
    {
        private const string PasswordAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789!#$%*+-=?@";

        public static async Task<int> RunAsync(IServiceProvider services, IConfiguration configuration)
        {
            using var scope = services.CreateScope();
            var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("sigao.api.Data.AdminAccountBootstrap");
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var passwords = scope.ServiceProvider.GetRequiredService<IPasswordService>();

            var email = configuration["CreateAdmin:Email"]?.Trim();
            var fullName = configuration["CreateAdmin:FullName"]?.Trim();
            if (string.IsNullOrEmpty(fullName)) fullName = "Administrateur SIGAO";
            if (string.IsNullOrEmpty(email) || !email.Contains('@'))
            {
                logger.LogError("--create-admin needs the address of the account: --CreateAdmin:Email=name@example.org");
                return 1;
            }

            try
            {
                if (!await db.Database.CanConnectAsync())
                {
                    logger.LogError("Admin account not created: the database is unreachable or does not exist.");
                    return 1;
                }
                if ((await db.Database.GetPendingMigrationsAsync()).Any())
                {
                    logger.LogError("Admin account not created: the schema is not current. Run --migrate first.");
                    return 1;
                }
                if (await db.Users.AnyAsync(u => u.Email == email))
                {
                    logger.LogError("Admin account not created: an account with this address already exists.");
                    return 1;
                }

                string password;
                do password = RandomNumberGenerator.GetString(PasswordAlphabet, 20);
                while (!passwords.ValidatePasswordComplexity(password));

                var now = DateTime.UtcNow;
                var user = new User
                {
                    FullName = fullName,
                    Email = email,
                    PasswordHash = passwords.HashPassword(password),
                    Role = UserRoles.Admin,
                    IsActive = true,
                    ForcePasswordChange = true,
                    PasswordLastChangedAt = now,
                    CreatedAt = now,
                    UpdatedAt = now,
                };
                db.Users.Add(user);
                await db.SaveChangesAsync();

                logger.LogInformation("Admin account {UserId} created for {Email}", user.Id, email);
                Console.WriteLine();
                Console.WriteLine($"Admin account created: {email}");
                Console.WriteLine($"Temporary password:    {password}");
                Console.WriteLine("It is shown only now. Sign in with it and choose a new password.");
                return 0;
            }
            catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException or InvalidOperationException or DbUpdateException)
            {
                logger.LogError(ex, "Admin account not created.");
                return 1;
            }
        }
    }
}
