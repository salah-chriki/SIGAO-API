using System.Security.Claims;
using sigao.api.DTOs;

namespace sigao.api.Interfaces
{
    public interface IJwtService
    {
        /// <summary>
        /// Generates a JWT token for the specified user
        /// </summary>
        /// <param name="user">User data to include in token claims</param>
        /// <returns>JWT token string</returns>
        string GenerateToken(UserDto user);

        /// <summary>
        /// Validates a JWT token and returns the claims principal
        /// </summary>
        /// <param name="token">JWT token to validate</param>
        /// <returns>ClaimsPrincipal if valid, null if invalid</returns>
        ClaimsPrincipal? ValidateToken(string token);

        /// <summary>
        /// Checks if a JWT token is expired
        /// </summary>
        /// <param name="token">JWT token to check</param>
        /// <returns>True if expired, false if still valid</returns>
        bool IsTokenExpired(string token);
    }
}
