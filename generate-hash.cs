// using System;
// using BCrypt.Net;

// class Program
// {
//     static void Main()
//     {
//         string password = "TempPass123!";
//         string hashedPassword = BCrypt.Net.BCrypt.HashPassword(password, 12);
        
//         Console.WriteLine($"Password: {password}");
//         Console.WriteLine($"Hashed: {hashedPassword}");
//         Console.WriteLine($"Length: {hashedPassword.Length}");
        
//         // Verify it works
//         bool isValid = BCrypt.Net.BCrypt.Verify(password, hashedPassword);
//         Console.WriteLine($"Verification: {isValid}");
        
//         // Generate SQL update statement
//         Console.WriteLine();
//         Console.WriteLine("SQL Update Statement:");
//         Console.WriteLine($"UPDATE Users SET PasswordHash = '{hashedPassword}', FailedLoginAttempts = 0, LockedUntil = NULL WHERE Email = 'admin@onssa.gov.ma';");
//     }
// }