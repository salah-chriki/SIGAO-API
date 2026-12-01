using sigao.api.Logging;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Services;

namespace sigao.api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthenticationService _authenticationService;
        private readonly IUserService _userService;
        private readonly ILogger<AuthController> _logger;
        private readonly IUserRepository _userRepository;
        private readonly IPasswordService _passwordService;
        private readonly IConfiguration _configuration;

        public AuthController(
            IAuthenticationService authenticationService,
            IUserService userService,
            ILogger<AuthController> logger,
            IUserRepository userRepository,
            IPasswordService passwordService,
            IConfiguration configuration)
        {
            _authenticationService = authenticationService;
            _userService = userService;
            _logger = logger;
            _userRepository = userRepository;
            _passwordService = passwordService;
            _configuration = configuration;
        }

        /// <summary>
        /// Authenticates a user with email and password
        /// </summary>
        /// <param name="request">Login credentials</param>
        /// <returns>JWT token and user information</returns>
        [HttpPost("login")]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth")]
        public async Task<IActionResult> Login([FromBody] AuthenticationRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("Login attempt with invalid model state for email: {Email}", request.Email);
                    return BadRequest(ModelState);
                }

                var response = await _authenticationService.AuthenticateAsync(request);

                // The outcome is logged once, as a security event, by AuthenticationService
                _logger.LogDebug("User {Email} logged in successfully", request.Email);
                return Ok(response);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogDebug("Login refused for email {Email}: {Message}", request.Email, ex.Message);
                return Unauthorized(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning("Login failed due to validation error for email {Email}: {Message}", request.Email, ex.Message);
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during login for email: {Email}", request.Email);
                return StatusCode(500, new { message = "An unexpected error occurred during login" });
            }
        }

        /// <summary>
        /// Logs out the current user
        /// </summary>
        /// <returns>Success response</returns>
        [HttpPost("logout")]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    _logger.LogWarning("Logout attempt without valid user ID in token");
                    return BadRequest(new { message = "Invalid user token" });
                }

                await _authenticationService.LogoutAsync(userId);

                _logger.LogSecurityEvent(LogLevel.Information, SecurityEvents.Logout, "User {UserId} logged out", userId);
                return Ok(new { message = "Logged out successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during logout");
                return StatusCode(500, new { message = "An unexpected error occurred during logout" });
            }
        }

        /// <summary>
        /// Changes the current user's password
        /// </summary>
        /// <param name="request">Current and new password</param>
        /// <returns>Success response</returns>
        [HttpPost("change-password")]
        [Authorize]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("Password change attempt with invalid model state");
                    return BadRequest(ModelState);
                }

                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    _logger.LogWarning("Password change attempt without valid user ID in token");
                    return BadRequest(new { message = "Invalid user token" });
                }

                var success = await _authenticationService.ChangePasswordAsync(userId, request);
                if (!success)
                {
                    _logger.LogWarning("Password change failed for user {UserId}", userId);
                    return BadRequest(new { message = "Current password is incorrect" });
                }

                _logger.LogInformation("Password changed successfully for user {UserId}", userId);
                return Ok(new { message = "Password changed successfully" });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning("Password change failed due to validation error: {Message}", ex.Message);
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during password change");
                return StatusCode(500, new { message = "An unexpected error occurred during password change" });
            }
        }

        /// <summary>
        /// Requests a password reset for a user by email
        /// </summary>
        /// <param name="request">Email for password reset</param>
        /// <returns>Success response</returns>
        [HttpPost("forgot-password")]
        [AllowAnonymous]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("Password reset request with invalid model state for email: {Email}", request.Email);
                    return BadRequest(ModelState);
                }

                // The e-mail is queued (PasswordResetMailer): a mail server failure or delay happens after this
                // answer, so it can't tell the caller whether the address has an account
                await _authenticationService.RequestPasswordResetAsync(request.Email);

                // We always return success for security reasons (don't reveal if email exists)
                return Ok(new { message = "If your email is registered, you will receive a password reset link shortly." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during password reset request for email: {Email}", request.Email);
                return StatusCode(500, new { message = "An unexpected error occurred during password reset request" });
            }
        }

        /// <summary>
        /// Resets a user's password using a reset token
        /// </summary>
        /// <param name="request">Token and new password</param>
        /// <returns>Success response</returns>
        [HttpPost("reset-password-with-token")]
        [AllowAnonymous]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth")]
        public async Task<IActionResult> ResetPasswordWithToken([FromBody] ResetPasswordTokenRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("Password reset with token attempt with invalid model state");
                    return BadRequest(ModelState);
                }

                var success = await _authenticationService.ResetPasswordWithTokenAsync(request.Token, request.NewPassword);
                if (!success)
                {
                    _logger.LogWarning("Password reset with token failed");
                    return BadRequest(new { message = "Invalid or expired reset token" });
                }

                _logger.LogInformation("Password reset successfully with token");
                return Ok(new { message = "Password reset successfully" });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning("Password reset with token failed due to validation error: {Message}", ex.Message);
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during password reset with token");
                return StatusCode(500, new { message = "An unexpected error occurred during password reset" });
            }
        }

        /// <summary>
        /// Creates a new user account (Admin only)
        /// </summary>
        /// <param name="request">User creation details</param>
        /// <param name="guard">Decides whether the caller may create this account</param>
        /// <returns>Created user information</returns>
        [HttpPost("create-user")]
        [Authorize]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request, [FromServices] IUserManagementGuard guard)
        {
            try
            {
                // Admin, or a user manager within their limits (UserManagementGuard)
                if (await guard.RefusalAsync(User, null, request.Role, request.Permissions) is { } reason)
                    return StatusCode(403, new { message = reason });
                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("User creation attempt with invalid model state for email: {Email}", request.Email);
                    return BadRequest(ModelState);
                }

                var adminUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userId = await _authenticationService.CreateUserAsync(request);

                // Get the created user details to return
                var userDto = await _userService.GetByIdWithDetailsAsync(userId);
                if (userDto == null)
                {
                    _logger.LogError("Created user not found after creation: {UserId}", userId);
                    return StatusCode(500, new { message = "User created but could not retrieve details" });
                }

                await guard.AuditAsync(UserAuditOperations.Create, userId, request.Email, new { role = request.Role, request.DirectionId, request.DivisionId, permissions = request.Permissions });
                _logger.LogSecurityEvent(LogLevel.Information, SecurityEvents.UserAdministration, "User {Email} created by admin {AdminUserId}", request.Email, adminUserId);
                return CreatedAtAction(nameof(GetUser), new { id = userId }, userDto);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning("User creation failed for email {Email}: {Message}", request.Email, ex.Message);
                return Conflict(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning("User creation failed due to validation error for email {Email}: {Message}", request.Email, ex.Message);
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during user creation for email: {Email}", request.Email);
                return StatusCode(500, new { message = "An unexpected error occurred during user creation" });
            }
        }

        /// <summary>
        /// Resets a user's password (Admin only)
        /// </summary>
        /// <param name="request">User ID and new password</param>
        /// <param name="guard">Decides whether the caller may manage this account</param>
        /// <returns>Success response</returns>
        [HttpPost("reset-password")]
        [Authorize]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, [FromServices] IUserManagementGuard guard)
        {
            try
            {
                if (await guard.RefusalAsync(User, request.UserId, null, null) is { } reason)
                    return StatusCode(403, new { message = reason });
                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("Password reset attempt with invalid model state for user: {UserId}", request.UserId);
                    return BadRequest(ModelState);
                }

                var adminUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var success = await _authenticationService.ResetPasswordAsync(request.UserId, request.NewPassword);
                if (!success)
                {
                    _logger.LogWarning("Password reset failed for user {UserId} by admin {AdminUserId}", request.UserId, adminUserId);
                    return BadRequest(new { message = "Password reset failed" });
                }

                await guard.AuditAsync(UserAuditOperations.PasswordReset, request.UserId, null);
                _logger.LogSecurityEvent(LogLevel.Information, SecurityEvents.UserAdministration, "Password reset for user {UserId} by admin {AdminUserId}", request.UserId, adminUserId);
                return Ok(new { message = "Password reset successfully" });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning("Password reset failed due to validation error for user {UserId}: {Message}", request.UserId, ex.Message);
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during password reset for user: {UserId}", request.UserId);
                return StatusCode(500, new { message = "An unexpected error occurred during password reset" });
            }
        }

        /// <summary>
        /// Checks if the current user's password needs to be changed
        /// </summary>
        /// <returns>Password status information</returns>
        [HttpGet("password-status")]
        [Authorize]
        public async Task<IActionResult> GetPasswordStatus()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    _logger.LogWarning("Password status check without valid user ID in token");
                    return BadRequest(new { message = "Invalid user token" });
                }

                var user = await _userRepository.GetByIdAsync(userId);
                if (user == null)
                {
                    _logger.LogWarning("Password status check for non-existent user: {UserId}", userId);
                    return NotFound(new { message = "User not found" });
                }

                var passwordExpirationDays = _configuration.GetValue<int>("Authentication:PasswordExpirationDays", 90);
                var passwordExpirationWarningDays = _configuration.GetValue<int>("Authentication:PasswordExpirationWarningDays", 7);

                var daysUntilExpiration = user.PasswordLastChangedAt.HasValue ?
                    passwordExpirationDays - (DateTime.UtcNow - user.PasswordLastChangedAt.Value).TotalDays :
                    passwordExpirationDays;

                var response = new PasswordStatusResponse
                {
                    PasswordLastChanged = user.PasswordLastChangedAt,
                    DaysUntilExpiration = Math.Max(0, Math.Ceiling(daysUntilExpiration)),
                    IsExpired = daysUntilExpiration <= 0,
                    NeedsChange = user.ForcePasswordChange || daysUntilExpiration <= 0,
                    Warning = daysUntilExpiration <= passwordExpirationWarningDays
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during password status check for user: {UserId}",
                    User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                return StatusCode(500, new { message = "An unexpected error occurred during password status check" });
            }
        }

        // Add a helper method to get user by ID (used in CreateUser)
        private async Task<IActionResult> GetUser(string id)
        {
            try
            {
                var userDto = await _userService.GetByIdWithDetailsAsync(id);
                if (userDto == null)
                {
                    return NotFound();
                }
                return Ok(userDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving user {UserId}", id);
                return StatusCode(500, new { message = "An error occurred while retrieving the user" });
            }
        }

        /// <summary>
        /// Gets the current authenticated user's information
        /// </summary>
        /// <returns>Current user details without password</returns>
        [HttpGet("users/me")]
        [Authorize]
        public async Task<IActionResult> GetCurrentUser()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var email = User.FindFirst(ClaimTypes.Email)?.Value;
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return Unauthorized(new { message = "Invalid token" });
                }

                // Get current user details with division information
                var userDto = await _userService.GetByIdWithDetailsAsync(userId);
                if (userDto == null)
                {
                    return NotFound(new { message = "User not found" });
                }

                _logger.LogInformation("Current user information retrieved for user {UserId}", userId);
                return Ok(userDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving current user information");
                return StatusCode(500, new { message = "An error occurred while retrieving user information" });
            }
        }

        // /// <summary>
        // /// Validates the current user's token
        // /// </summary>
        // /// <returns>Token validation result</returns>
        [HttpGet("validate")]
        [Authorize]
        public async Task<IActionResult> ValidateToken()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var email = User.FindFirst(ClaimTypes.Email)?.Value;
                var role = User.FindFirst(ClaimTypes.Role)?.Value;

                if (string.IsNullOrEmpty(userId))
                {
                    return BadRequest(new { message = "Invalid token" });
                }

                // Get current user details with division information
                var userDto = await _userService.GetByIdWithDetailsAsync(userId);
                if (userDto == null)
                {
                    return Unauthorized(new { message = "User not found" });
                }

                return Ok(new
                {
                    valid = true,
                    user = userDto
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during token validation");
                return StatusCode(500, new { message = "An error occurred during token validation" });
            }
        }



    }
}
