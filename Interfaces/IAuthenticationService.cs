using sigao.api.DTOs;

namespace sigao.api.Interfaces
{
    public interface IAuthenticationService
    {
        /// <summary>
        /// Authenticates a user with email and password
        /// </summary>
        /// <param name="request">Authentication request containing email and password</param>
        /// <returns>Authentication response with token and user information</returns>
        Task<AuthenticationResponse> AuthenticateAsync(AuthenticationRequest request);

        /// <summary>
        /// Validates a JWT token
        /// </summary>
        /// <param name="token">JWT token to validate</param>
        /// <returns>True if token is valid, false otherwise</returns>
        Task<bool> ValidateTokenAsync(string token);

        /// <summary>
        /// Logs out a user by invalidating their session
        /// </summary>
        /// <param name="userId">ID of the user to log out</param>
        /// <returns>Task representing the logout operation</returns>
        Task LogoutAsync(string userId);

        /// <summary>
        /// Changes a user's password
        /// </summary>
        /// <param name="userId">ID of the user changing password</param>
        /// <param name="request">Password change request with current and new password</param>
        /// <returns>True if password was changed successfully, false otherwise</returns>
        Task<bool> ChangePasswordAsync(string userId, ChangePasswordRequest request);

        /// <summary>
        /// Creates a new user account (admin only)
        /// </summary>
        /// <param name="request">User creation request with user details</param>
        /// <returns>ID of the created user</returns>
        Task<string> CreateUserAsync(CreateUserRequest request);

        /// <summary>
        /// Resets a user's password (admin only)
        /// </summary>
        /// <param name="userId">ID of the user whose password to reset</param>
        /// <param name="newPassword">New password to set</param>
        /// <returns>True if password was reset successfully, false otherwise</returns>
        Task<bool> ResetPasswordAsync(string userId, string newPassword);
        
        /// <summary>
        /// Requests a password reset for a user by email
        /// </summary>
        /// <param name="email">Email of the user requesting password reset</param>
        /// <returns>Task representing the password reset request operation</returns>
        Task RequestPasswordResetAsync(string email);

        /// <summary>
        /// Resets a user's password using a reset token
        /// </summary>
        /// <param name="token">Password reset token</param>
        /// <param name="newPassword">New password to set</param>
        /// <returns>True if password was reset successfully, false otherwise</returns>
        Task<bool> ResetPasswordWithTokenAsync(string token, string newPassword);
    }
}