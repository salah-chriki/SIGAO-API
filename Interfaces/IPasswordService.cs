namespace sigao.api.Interfaces
{
    public interface IPasswordService
    {
        /// <summary>
        /// Hashes a plain text password using bcrypt
        /// </summary>
        /// <param name="password">The plain text password to hash</param>
        /// <returns>The hashed password</returns>
        string HashPassword(string password);

        /// <summary>
        /// Verifies a plain text password against a hashed password
        /// </summary>
        /// <param name="password">The plain text password to verify</param>
        /// <param name="hashedPassword">The hashed password to verify against</param>
        /// <returns>True if the password matches, false otherwise</returns>
        bool VerifyPassword(string password, string hashedPassword);

        /// <summary>
        /// Validates password complexity based on configured requirements
        /// </summary>
        /// <param name="password">The password to validate</param>
        /// <returns>True if the password meets complexity requirements, false otherwise</returns>
        bool ValidatePasswordComplexity(string password);

        /// <summary>
        /// Generates a secure random password that meets complexity requirements
        /// </summary>
        /// <returns>A secure random password</returns>
        string GenerateSecurePassword();
    }
}
