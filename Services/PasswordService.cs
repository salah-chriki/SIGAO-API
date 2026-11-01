using BCrypt.Net;
using Microsoft.Extensions.Options;
using sigao.api.Interfaces;
using System.Text;
using System.Text.RegularExpressions;

namespace sigao.api.Services
{
    public class PasswordComplexityOptions
    {
        public int MinLength { get; set; } = 8;
        public bool RequireUppercase { get; set; } = true;
        public bool RequireLowercase { get; set; } = true;
        public bool RequireDigit { get; set; } = true;
        public bool RequireSpecialChar { get; set; } = true;
    }

    public class AuthenticationOptions
    {
        public int MaxFailedAttempts { get; set; } = 5;
        public int LockoutDurationMinutes { get; set; } = 15;
        public PasswordComplexityOptions PasswordComplexity { get; set; } = new();
        // Password expiration settings
        public int PasswordExpirationDays { get; set; } = 90; // Default to 90 days
        public int PasswordExpirationWarningDays { get; set; } = 7; // Warn 7 days before expiration
    }

    public class PasswordService : IPasswordService
    {
        private readonly PasswordComplexityOptions _passwordComplexity;
        private const int BcryptWorkFactor = 12;

        public PasswordService(IOptions<AuthenticationOptions> authOptions)
        {
            _passwordComplexity = authOptions.Value.PasswordComplexity;
        }

        public string HashPassword(string password)
        {
            if (string.IsNullOrEmpty(password))
                throw new ArgumentException("Password cannot be null or empty", nameof(password));

            return BCrypt.Net.BCrypt.HashPassword(password, BcryptWorkFactor);
        }

        public bool VerifyPassword(string password, string hashedPassword)
        {
            if (string.IsNullOrEmpty(password))
                return false;

            if (string.IsNullOrEmpty(hashedPassword))
                return false;

            try
            {
                return BCrypt.Net.BCrypt.Verify(password, hashedPassword);
            }
            catch
            {
                // Return false for any bcrypt verification errors
                return false;
            }
        }

        public bool ValidatePasswordComplexity(string password)
        {
            if (string.IsNullOrEmpty(password))
                return false;

            // Check minimum length
            if (password.Length < _passwordComplexity.MinLength)
                return false;

            // Check uppercase requirement
            if (_passwordComplexity.RequireUppercase && !password.Any(char.IsUpper))
                return false;

            // Check lowercase requirement
            if (_passwordComplexity.RequireLowercase && !password.Any(char.IsLower))
                return false;

            // Check digit requirement
            if (_passwordComplexity.RequireDigit && !password.Any(char.IsDigit))
                return false;

            // Check special character requirement
            if (_passwordComplexity.RequireSpecialChar && !HasSpecialCharacter(password))
                return false;

            return true;
        }

        public string GenerateSecurePassword()
        {
            const string uppercaseChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            const string lowercaseChars = "abcdefghijklmnopqrstuvwxyz";
            const string digitChars = "0123456789";
            const string specialChars = "!@#$%^&*()_+-=[]{}|;:,.<>?";

            var random = new Random();
            var password = new StringBuilder();

            // Ensure at least one character from each required category
            if (_passwordComplexity.RequireUppercase)
                password.Append(uppercaseChars[random.Next(uppercaseChars.Length)]);

            if (_passwordComplexity.RequireLowercase)
                password.Append(lowercaseChars[random.Next(lowercaseChars.Length)]);

            if (_passwordComplexity.RequireDigit)
                password.Append(digitChars[random.Next(digitChars.Length)]);

            if (_passwordComplexity.RequireSpecialChar)
                password.Append(specialChars[random.Next(specialChars.Length)]);

            // Fill the rest with random characters from all allowed categories
            var allChars = new StringBuilder();
            if (_passwordComplexity.RequireUppercase || !_passwordComplexity.RequireLowercase)
                allChars.Append(uppercaseChars);
            if (_passwordComplexity.RequireLowercase || !_passwordComplexity.RequireUppercase)
                allChars.Append(lowercaseChars);
            if (_passwordComplexity.RequireDigit)
                allChars.Append(digitChars);
            if (_passwordComplexity.RequireSpecialChar)
                allChars.Append(specialChars);

            // If no requirements are set, use all character types
            if (allChars.Length == 0)
                allChars.Append(uppercaseChars + lowercaseChars + digitChars + specialChars);

            var allCharsString = allChars.ToString();
            var remainingLength = Math.Max(_passwordComplexity.MinLength - password.Length, 4);

            for (int i = 0; i < remainingLength; i++)
            {
                password.Append(allCharsString[random.Next(allCharsString.Length)]);
            }

            // Shuffle the password to avoid predictable patterns
            return ShuffleString(password.ToString(), random);
        }

        private static bool HasSpecialCharacter(string password)
        {
            return password.Any(c => !char.IsLetterOrDigit(c));
        }

        private static string ShuffleString(string input, Random random)
        {
            var array = input.ToCharArray();
            for (int i = array.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (array[i], array[j]) = (array[j], array[i]);
            }
            return new string(array);
        }
    }
}
