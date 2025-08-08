using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Mappers;

namespace sigao.api.Services
{
    public class AuthenticationService : IAuthenticationService
    {
        private readonly IUserRepository _userRepository;
        private readonly IPasswordService _passwordService;
        private readonly IJwtService _jwtService;
        private readonly ILogger<AuthenticationService> _logger;
        private readonly IConfiguration _configuration;

        // Configuration values for rate limiting and lockout
        private readonly int _maxFailedAttempts;
        private readonly int _lockoutDurationMinutes;

        public AuthenticationService(
            IUserRepository userRepository,
            IPasswordService passwordService,
            IJwtService jwtService,
            ILogger<AuthenticationService> logger,
            IConfiguration configuration
        )
        {
            _userRepository = userRepository;
            _passwordService = passwordService;
            _jwtService = jwtService;
            _logger = logger;
            _configuration = configuration;

            // Load configuration values with defaults
            _maxFailedAttempts = _configuration.GetValue<int>(
                "Authentication:MaxFailedAttempts",
                5
            );
            _lockoutDurationMinutes = _configuration.GetValue<int>(
                "Authentication:LockoutDurationMinutes",
                15
            );
        }

        public async Task<AuthenticationResponse> AuthenticateAsync(AuthenticationRequest request)
        {
            _logger.LogInformation("Authentication attempt for email: {Email}", request.Email);

            try
            {
                // Get user by email with division details to populate DirectionId
                var user = await _userRepository.GetByEmailWithDetailsAsync(request.Email);
                if (user == null)
                {
                    _logger.LogWarning(
                        "Authentication failed: User not found for email {Email}",
                        request.Email
                    );
                    throw new UnauthorizedAccessException("Invalid email or password");
                }

                // Check if user is active
                if (!user.IsActive)
                {
                    _logger.LogWarning(
                        "Authentication failed: User account is inactive for email {Email}",
                        request.Email
                    );
                    throw new UnauthorizedAccessException("User account is inactive");
                }

                // Check if account is locked
                if (IsAccountLocked(user))
                {
                    _logger.LogWarning(
                        "Authentication failed: Account is locked for email {Email}",
                        request.Email
                    );
                    throw new UnauthorizedAccessException(
                        "Account is temporarily locked due to multiple failed login attempts"
                    );
                }

                // Verify password
                if (!_passwordService.VerifyPassword(request.Password, user.PasswordHash))
                {
                    _logger.LogWarning(
                        "Authentication failed: Invalid password for email {Email}",
                        request.Email
                    );

                    // Increment failed login attempts
                    await IncrementFailedLoginAttemptsAsync(user);

                    throw new UnauthorizedAccessException("Invalid email or password");
                }

                // Reset failed login attempts on successful login
                await ResetFailedLoginAttemptsAsync(user);

                // Update last login time
                user.LastLoginAt = DateTime.UtcNow;
                await _userRepository.UpdateAsync(user);

                // Generate JWT token
                var userDto = UserMapper.ToDto(user);
                var token = _jwtService.GenerateToken(userDto);

                // Calculate token expiration
                var expirationMinutes = _configuration.GetValue<int>("Jwt:ExpirationMinutes", 30);
                var expiresAt = DateTime.UtcNow.AddMinutes(expirationMinutes);

                _logger.LogInformation(
                    "Authentication successful for email: {Email}",
                    request.Email
                );

                return new AuthenticationResponse
                {
                    Token = token,
                    User = userDto,
                    ExpiresAt = expiresAt,
                };
            }
            catch (UnauthorizedAccessException)
            {
                throw; // Re-throw authorization exceptions
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error occurred during authentication for email: {Email}",
                    request.Email
                );
                throw new InvalidOperationException("An error occurred during authentication");
            }
        }

        public async Task<bool> ValidateTokenAsync(string token)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(token))
                    return false;

                // Check if token is expired
                if (_jwtService.IsTokenExpired(token))
                    return false;

                // Validate token signature and claims
                var claimsPrincipal = _jwtService.ValidateToken(token);
                if (claimsPrincipal == null)
                    return false;

                // Get user ID from token claims
                var userIdClaim = claimsPrincipal.FindFirst("sub")?.Value;
                if (string.IsNullOrWhiteSpace(userIdClaim))
                    return false;

                // Verify user still exists and is active
                var user = await _userRepository.GetByIdAsync(userIdClaim);
                if (user == null || !user.IsActive)
                    return false;

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during token validation");
                return false;
            }
        }

        public async Task LogoutAsync(string userId)
        {
            _logger.LogInformation("Logout requested for user: {UserId}", userId);

            try
            {
                // In a JWT-based system, logout is typically handled client-side
                // by discarding the token. However, we can log the logout event
                // and potentially implement token blacklisting in the future.

                var user = await _userRepository.GetByIdAsync(userId);
                if (user != null)
                {
                    _logger.LogInformation("User {UserId} logged out successfully", userId);
                }
                else
                {
                    _logger.LogWarning("Logout attempted for non-existent user: {UserId}", userId);
                }

                // For now, this is a no-op as JWT tokens are stateless
                // In a future implementation, we could maintain a token blacklist
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during logout for user: {UserId}", userId);
                throw new InvalidOperationException("An error occurred during logout");
            }
        }

        public async Task<bool> ChangePasswordAsync(string userId, ChangePasswordRequest request)
        {
            _logger.LogInformation("Password change requested for user: {UserId}", userId);

            try
            {
                // Get user
                var user = await _userRepository.GetByIdAsync(userId);
                if (user == null)
                {
                    _logger.LogWarning("Password change failed: User not found {UserId}", userId);
                    return false;
                }

                // Verify current password
                if (!_passwordService.VerifyPassword(request.CurrentPassword, user.PasswordHash))
                {
                    _logger.LogWarning(
                        "Password change failed: Invalid current password for user {UserId}",
                        userId
                    );
                    return false;
                }

                // Validate new password complexity
                if (!_passwordService.ValidatePasswordComplexity(request.NewPassword))
                {
                    _logger.LogWarning(
                        "Password change failed: New password does not meet complexity requirements for user {UserId}",
                        userId
                    );
                    throw new ArgumentException(
                        "New password does not meet complexity requirements"
                    );
                }

                // Hash new password
                var newPasswordHash = _passwordService.HashPassword(request.NewPassword);

                // Update user password
                user.PasswordHash = newPasswordHash;
                user.UpdatedAt = DateTime.UtcNow;

                await _userRepository.UpdateAsync(user);

                _logger.LogInformation("Password changed successfully for user: {UserId}", userId);
                return true;
            }
            catch (ArgumentException)
            {
                throw; // Re-throw validation exceptions
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error occurred during password change for user: {UserId}",
                    userId
                );
                throw new InvalidOperationException("An error occurred during password change");
            }
        }

        public async Task<string> CreateUserAsync(CreateUserRequest request)
        {
            _logger.LogInformation("User creation requested for email: {Email}", request.Email);

            try
            {
                // Check if user with email already exists (no need for details here, just checking existence)
                var existingUser = await _userRepository.GetByEmailAsync(request.Email);
                if (existingUser != null)
                {
                    _logger.LogWarning(
                        "User creation failed: Email already exists {Email}",
                        request.Email
                    );
                    throw new InvalidOperationException("User with this email already exists");
                }

                // Validate password complexity
                if (!_passwordService.ValidatePasswordComplexity(request.Password))
                {
                    _logger.LogWarning(
                        "User creation failed: Password does not meet complexity requirements for email {Email}",
                        request.Email
                    );
                    throw new ArgumentException("Password does not meet complexity requirements");
                }

                // Hash password
                var passwordHash = _passwordService.HashPassword(request.Password);

                // Create user entity
                var user = new User
                {
                    Id = Guid.NewGuid().ToString(),
                    FullName = request.FullName,
                    Email = request.Email,
                    PasswordHash = passwordHash,
                    Role = request.Role,
                    DivisionId = request.DivisionId,
                    IsActive = true,
                    FailedLoginAttempts = 0,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                };

                // Save user
                var createdUser = await _userRepository.AddAsync(user);

                _logger.LogInformation(
                    "User created successfully with ID: {UserId} for email: {Email}",
                    createdUser.Id,
                    request.Email
                );
                return createdUser.Id;
            }
            catch (InvalidOperationException)
            {
                throw; // Re-throw business logic exceptions
            }
            catch (ArgumentException)
            {
                throw; // Re-throw validation exceptions
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error occurred during user creation for email: {Email}",
                    request.Email
                );
                throw new InvalidOperationException("An error occurred during user creation");
            }
        }

        public async Task<bool> ResetPasswordAsync(string userId, string newPassword)
        {
            _logger.LogInformation("Password reset requested for user: {UserId}", userId);

            try
            {
                // Get user
                var user = await _userRepository.GetByIdAsync(userId);
                if (user == null)
                {
                    _logger.LogWarning("Password reset failed: User not found {UserId}", userId);
                    return false;
                }

                // Validate new password complexity
                if (!_passwordService.ValidatePasswordComplexity(newPassword))
                {
                    _logger.LogWarning(
                        "Password reset failed: New password does not meet complexity requirements for user {UserId}",
                        userId
                    );
                    throw new ArgumentException(
                        "New password does not meet complexity requirements"
                    );
                }

                // Hash new password
                var newPasswordHash = _passwordService.HashPassword(newPassword);

                // Update user password and reset failed login attempts
                user.PasswordHash = newPasswordHash;
                user.FailedLoginAttempts = 0;
                user.LockedUntil = null;
                user.UpdatedAt = DateTime.UtcNow;

                await _userRepository.UpdateAsync(user);

                _logger.LogInformation("Password reset successfully for user: {UserId}", userId);
                return true;
            }
            catch (ArgumentException)
            {
                throw; // Re-throw validation exceptions
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error occurred during password reset for user: {UserId}",
                    userId
                );
                throw new InvalidOperationException("An error occurred during password reset");
            }
        }

        #region Private Helper Methods

        private bool IsAccountLocked(User user)
        {
            if (user.LockedUntil == null)
                return false;

            // Check if lockout period has expired
            if (user.LockedUntil <= DateTime.UtcNow)
            {
                // Lockout has expired, reset the lockout
                return false;
            }

            return true;
        }

        private async Task IncrementFailedLoginAttemptsAsync(User user)
        {
            user.FailedLoginAttempts++;

            // Lock account if max attempts reached
            if (user.FailedLoginAttempts >= _maxFailedAttempts)
            {
                user.LockedUntil = DateTime.UtcNow.AddMinutes(_lockoutDurationMinutes);
                _logger.LogWarning(
                    "Account locked for user {UserId} due to {FailedAttempts} failed login attempts",
                    user.Id,
                    user.FailedLoginAttempts
                );
            }

            user.UpdatedAt = DateTime.UtcNow;
            await _userRepository.UpdateAsync(user);
        }

        private async Task ResetFailedLoginAttemptsAsync(User user)
        {
            if (user.FailedLoginAttempts > 0 || user.LockedUntil != null)
            {
                user.FailedLoginAttempts = 0;
                user.LockedUntil = null;
                user.UpdatedAt = DateTime.UtcNow;
                await _userRepository.UpdateAsync(user);
            }
        }

        #endregion
    }
}
