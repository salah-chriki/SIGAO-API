// using BCrypt.Net;

// public class HashGenerator
// {
//     public static void Main(string[] args)
//     {
//         string password = "TempPass123!";
//         string hashedPassword = BCrypt.HashPassword(password, 12);
        
//         Console.WriteLine($"Original Password: {password}");
//         Console.WriteLine($"BCrypt Hash: {hashedPassword}");
//         Console.WriteLine($"Hash Length: {hashedPassword.Length}");
        
//         // Verify the hash works
//         bool isValid = BCrypt.Verify(password, hashedPassword);
//         Console.WriteLine($"Hash Verification: {isValid}");
        
//         Console.WriteLine("\n--- SQL UPDATE STATEMENT ---");
//         Console.WriteLine($"UPDATE Users SET PasswordHash = '{hashedPassword}', FailedLoginAttempts = 0, LockedUntil = NULL, UpdatedAt = GETUTCDATE() WHERE Email = 'admin@onssa.gov.ma';");
        
//         Console.WriteLine("\n--- VERIFICATION QUERY ---");
//         Console.WriteLine("SELECT Id, Email, PasswordHash, FailedLoginAttempts, LockedUntil FROM Users WHERE Email = 'admin@onssa.gov.ma';");
//     }
// }