using sigao.api.Logging;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Mappers;
using System.Security.Cryptography;
using sigao.api.Models;

namespace sigao.api.Services
{
    public class AuthenticationService : IAuthenticationService
    {
        private readonly IUserRepository _userRepository;
        private readonly IPasswordService _passwordService;
        private readonly IJwtService _jwtService;
        private readonly ILogger<AuthenticationService> _logger;
        private readonly IConfiguration _configuration;
        private readonly IPasswordResetMailer _resetMail;

        // Configuration values for rate limiting and lockout
        private readonly int _maxFailedAttempts;
        private readonly int _lockoutDurationMinutes;
        private readonly int _passwordExpirationDays;

        public AuthenticationService(
            IUserRepository userRepository,
            IPasswordService passwordService,
            IJwtService jwtService,
            ILogger<AuthenticationService> logger,
            IConfiguration configuration,
            IPasswordResetMailer resetMail
        )
        {
            _userRepository = userRepository;
            _passwordService = passwordService;
            _jwtService = jwtService;
            _logger = logger;
            _configuration = configuration;
            _resetMail = resetMail;

            // Load configuration values with defaults
            _maxFailedAttempts = _configuration.GetValue<int>(
                "Authentication:MaxFailedAttempts",
                5
            );
            _lockoutDurationMinutes = _configuration.GetValue<int>(
                "Authentication:LockoutDurationMinutes",
                15
            );
            _passwordExpirationDays = _configuration.GetValue<int>(
                "Authentication:PasswordExpirationDays",
                90
            );
        }

        public async Task<AuthenticationResponse> AuthenticateAsync(AuthenticationRequest request)
        {
            _logger.LogDebug("Authentication attempt for email: {Email}", request.Email);

            try
            {
                // Get user by email with division details to populate DirectionId
                var user = await _userRepository.GetByEmailWithDetailsAsync(request.Email);
                if (user == null)
                {
                    // Same bcrypt work as a real account, so the answer time does not tell which e-mails exist
                    _passwordService.VerifyPassword(request.Password ?? string.Empty, TimingEqualizerHash);
                    _logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.LoginFailed,
                        "Authentication failed: User not found for email {Email}",
                        request.Email
                    );
                    throw new UnauthorizedAccessException(InvalidCredentials);
                }

                // A locked account answers like a wrong password, without checking the password: a distinct message
                // told anyone which e-mails have an account, and checking the password here would turn the lockout
                // into an oracle for it. Its holder learns about the lock from the 15-minute wait or the administrator.
                if (IsAccountLocked(user))
                {
                    _logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.LoginFailed,
                        "Authentication failed: Account is locked for email {Email} (user {UserId})",
                        request.Email, user.Id
                    );
                    throw new UnauthorizedAccessException(InvalidCredentials);
                }

                // Verify password
                if (!_passwordService.VerifyPassword(request.Password, user.PasswordHash))
                {
                    _logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.LoginFailed,
                        "Authentication failed: Invalid password for email {Email} (user {UserId})",
                        request.Email, user.Id
                    );

                    // Increment failed login attempts
                    await IncrementFailedLoginAttemptsAsync(user);

                    throw new UnauthorizedAccessException(InvalidCredentials);
                }

                // Deactivation is only revealed to someone who proved they hold the password
                if (!user.IsActive)
                {
                    _logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.LoginFailed,
                        "Authentication failed: User account is inactive for email {Email} (user {UserId})",
                        request.Email, user.Id
                    );
                    throw new UnauthorizedAccessException("User account is inactive");
                }

                // Check if password has expired
                if (IsPasswordExpired(user))
                {
                    _logger.LogWarning(
                        "Password expired for user {Email} (user {UserId}): a password change is forced at sign-in",
                        request.Email, user.Id
                    );
                    // Set force password change flag
                    user.ForcePasswordChange = true;
                    await _userRepository.UpdateAsync(user);
                    // throw new UnauthorizedAccessException("Password has expired. Please change your password.");
                }

                // Reset failed login attempts on successful login
                await ResetFailedLoginAttemptsAsync(user);

                // Update last login time
                user.LastLoginAt = DateTime.UtcNow;
                // Update password last changed time if not set
                if (!user.PasswordLastChangedAt.HasValue)
                {
                    user.PasswordLastChangedAt = DateTime.UtcNow;
                }
                await _userRepository.UpdateAsync(user);

                // Generate JWT token
                var userDto = UserMapper.ToDto(user);
                var token = _jwtService.GenerateToken(userDto);

                // Calculate token expiration
                var ExpirationHours = _configuration.GetValue<int>("Jwt:ExpirationHours", 24);
                var expiresAt = DateTime.UtcNow.AddHours(ExpirationHours);

                _logger.LogSecurityEvent(LogLevel.Information, SecurityEvents.LoginSucceeded,
                    "Authentication successful for email: {Email} (user {UserId})",
                    request.Email, user.Id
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

                // Check if password has expired
                if (IsPasswordExpired(user))
                {
                    return false;
                }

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
                    // Every token issued so far stops working (Program.cs OnTokenValidated): a copied token dies
                    // with the session. Sign-out ends the user's sessions on every device.
                    RevokeSessions(user);
                    await _userRepository.UpdateAsync(user);
                    _logger.LogDebug("User {UserId} logged out successfully", userId);
                }
                else
                {
                    _logger.LogWarning("Logout attempted for non-existent user: {UserId}", userId);
                }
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
                    _logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.PasswordChangeFailed, "Password change failed: User not found {UserId}", userId);
                    return false;
                }

                // The current password is checked under the sign-in lockout: without it, anyone holding a session
                // (an unlocked workstation, a stolen token) could guess the password without limit (security audit
                // R3-03). A locked account is refused without checking, as at sign-in.
                if (IsAccountLocked(user))
                {
                    _logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.PasswordChangeFailed,
                        "Password change refused: account locked for user {UserId}", userId);
                    return false;
                }

                // Verify current password
                if (!_passwordService.VerifyPassword(request.CurrentPassword, user.PasswordHash))
                {
                    _logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.PasswordChangeFailed,
                        "Password change failed: Invalid current password for user {UserId}",
                        userId
                    );
                    await IncrementFailedLoginAttemptsAsync(user);
                    return false;
                }

                // Validate new password complexity
                if (!_passwordService.ValidatePasswordComplexity(request.NewPassword))
                {
                    _logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.PasswordChangeFailed,
                        "Password change failed: New password does not meet complexity requirements for user {UserId}",
                        userId
                    );
                    throw new ArgumentException(
                        "New password does not meet complexity requirements"
                    );
                }

                // Check if new password is the same as current password
                if (_passwordService.VerifyPassword(request.NewPassword, user.PasswordHash))
                {
                    _logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.PasswordChangeFailed,
                        "Password change failed: New password is the same as current password for user {UserId}",
                        userId
                    );
                    throw new ArgumentException(
                        "New password must be different from current password"
                    );
                }

                // Hash new password
                var newPasswordHash = _passwordService.HashPassword(request.NewPassword);

                // Update user password
                user.PasswordHash = newPasswordHash;
                user.UpdatedAt = DateTime.UtcNow;
                user.PasswordLastChangedAt = DateTime.UtcNow;
                user.ForcePasswordChange = false; // Reset force password change flag
                user.FailedLoginAttempts = 0;
                user.LockedUntil = null;
                RevokeSessions(user); // the client signs in again with the new password

                await _userRepository.UpdateAsync(user);

                _logger.LogSecurityEvent(LogLevel.Information, SecurityEvents.PasswordChanged, "Password changed successfully for user: {UserId}", userId);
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
                    Role = UserRoles.Require(request.Role),
                    DivisionId = request.DivisionId,
                    IsActive = true,
                    FailedLoginAttempts = 0,
                    PasswordLastChangedAt = DateTime.UtcNow, // Set password change time on creation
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
                    _logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.PasswordResetFailed, "Password reset failed: User not found {UserId}", userId);
                    return false;
                }

                // Validate new password complexity
                if (!_passwordService.ValidatePasswordComplexity(newPassword))
                {
                    _logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.PasswordResetFailed,
                        "Password reset failed: New password does not meet complexity requirements for user {UserId}",
                        userId
                    );
                    throw new ArgumentException(
                        "New password does not meet complexity requirements"
                    );
                }

                // Check if new password is the same as current password
                if (_passwordService.VerifyPassword(newPassword, user.PasswordHash))
                {
                    _logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.PasswordResetFailed,
                        "Password reset failed: New password is the same as current password for user {UserId}",
                        userId
                    );
                    throw new ArgumentException(
                        "New password must be different from current password"
                    );
                }

                // Hash new password
                var newPasswordHash = _passwordService.HashPassword(newPassword);

                // Update user password and reset failed login attempts
                user.PasswordHash = newPasswordHash;
                user.FailedLoginAttempts = 0;
                user.LockedUntil = null;
                user.UpdatedAt = DateTime.UtcNow;
                user.PasswordLastChangedAt = DateTime.UtcNow; // Update password change time
                user.ForcePasswordChange = false; // Reset force password change flag
                // Clear any existing password reset token
                user.PasswordResetToken = null;
                user.PasswordResetTokenExpiry = null;
                RevokeSessions(user); // whoever held the old password is signed out

                await _userRepository.UpdateAsync(user);

                _logger.LogSecurityEvent(LogLevel.Information, SecurityEvents.PasswordResetCompleted, "Password reset successfully for user: {UserId}", userId);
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

        public async Task RequestPasswordResetAsync(string email)
        {
            _logger.LogInformation("Password reset requested for email: {Email}", email);

            try
            {
                // Get user by email
                var user = await _userRepository.GetByEmailAsync(email);
                if (user == null)
                {
                    // We don't reveal if the email exists or not for security reasons
                    _logger.LogSecurityEvent(LogLevel.Information, SecurityEvents.PasswordResetRequested, "Password reset requested for non-existent email: {Email}", email);
                    return;
                }

                // Check if user is active
                if (!user.IsActive)
                {
                    _logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.PasswordResetRequested, "Password reset requested for inactive user: {Email}", email);
                    return;
                }

                // One e-mail a minute per address, whoever asks and from wherever: the per-IP rate limit can be
                // dodged by changing IP (or the forwarded header), and each request mails the account's owner
                if (user.PasswordResetTokenExpiry is { } pending && pending - ResetTokenLifetime > DateTime.UtcNow - ResetRequestInterval)
                {
                    _logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.PasswordResetRequested,
                        "Password reset for {Email} not re-sent: one was sent less than a minute ago", email);
                    return;
                }

                // Generate a secure reset token
                var resetToken = GenerateSecureToken();

                // Set token expiration (1 hour from now)
                var tokenExpiry = DateTime.UtcNow.Add(ResetTokenLifetime);

                // Update user with reset token; only its hash is stored, the e-mail carries the token (audit SEC-01)
                user.PasswordResetToken = HashResetToken(resetToken);
                user.PasswordResetTokenExpiry = tokenExpiry;
                user.UpdatedAt = DateTime.UtcNow;

                await _userRepository.UpdateAsync(user);

                // Sent by a background worker once this request has answered: waiting for the mail server made an
                // existing address answer slower than an unknown one (PasswordResetMailer)
                _resetMail.Enqueue(email, resetToken);

                _logger.LogSecurityEvent(LogLevel.Information, SecurityEvents.PasswordResetRequested, "Password reset token generated and queued for email: {Email}", email);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error occurred during password reset request for email: {Email}",
                    email
                );
                throw new InvalidOperationException("An error occurred during password reset request");
            }
        }

        public async Task<bool> ResetPasswordWithTokenAsync(string token, string newPassword)
        {
            _logger.LogInformation("Password reset with token requested");

            try
            {
                // Validate new password complexity
                if (!_passwordService.ValidatePasswordComplexity(newPassword))
                {
                    _logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.PasswordResetFailed, "Password reset failed: New password does not meet complexity requirements");
                    throw new ArgumentException("New password does not meet complexity requirements");
                }

                // Find user by reset token (stored hashed)
                var tokenHash = HashResetToken(token ?? string.Empty);
                var targetUser = (await _userRepository.FindAsync(u => u.PasswordResetToken == tokenHash)).FirstOrDefault();

                if (targetUser == null)
                {
                    _logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.PasswordResetFailed, "Password reset failed: Invalid or expired token");
                    return false;
                }

                // Check if token has expired
                if (!targetUser.PasswordResetTokenExpiry.HasValue || targetUser.PasswordResetTokenExpiry < DateTime.UtcNow)
                {
                    _logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.PasswordResetFailed, "Password reset failed: Token has expired");
                    return false;
                }

                // Check if new password is the same as current password
                if (_passwordService.VerifyPassword(newPassword, targetUser.PasswordHash))
                {
                    _logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.PasswordResetFailed, "Password reset failed: New password is the same as current password for user {UserId}", targetUser.Id);
                    throw new ArgumentException("New password must be different from current password");
                }

                // Hash new password
                var newPasswordHash = _passwordService.HashPassword(newPassword);

                // Update user password and clear reset token
                targetUser.PasswordHash = newPasswordHash;
                targetUser.FailedLoginAttempts = 0;
                targetUser.LockedUntil = null;
                targetUser.UpdatedAt = DateTime.UtcNow;
                targetUser.PasswordLastChangedAt = DateTime.UtcNow;
                targetUser.ForcePasswordChange = false;
                // Clear the reset token
                targetUser.PasswordResetToken = null;
                targetUser.PasswordResetTokenExpiry = null;
                RevokeSessions(targetUser); // whoever held the old password is signed out

                await _userRepository.UpdateAsync(targetUser);

                _logger.LogSecurityEvent(LogLevel.Information, SecurityEvents.PasswordResetCompleted, "Password reset successfully for user: {UserId}", targetUser.Id);
                return true;
            }
            catch (ArgumentException)
            {
                throw; // Re-throw validation exceptions
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during password reset with token");
                throw new InvalidOperationException("An error occurred during password reset");
            }
        }

        #region Private Helper Methods

        private const string InvalidCredentials = "Invalid email or password";
        private static readonly TimeSpan ResetTokenLifetime = TimeSpan.FromHours(1);
        private static readonly TimeSpan ResetRequestInterval = TimeSpan.FromMinutes(1);

        // A bcrypt hash of a random string, at the work factor PasswordService uses: verifying against it costs what
        // verifying a real account costs
        private static readonly string TimingEqualizerHash =
            BCrypt.Net.BCrypt.HashPassword(Convert.ToBase64String(RandomNumberGenerator.GetBytes(16)), 12);

        /// <summary>Tokens issued before now stop being accepted (see User.SessionsValidFrom).</summary>
        public static void RevokeSessions(User user)
        {
            // whole milliseconds, the precision of the token's issue-time claim
            var now = DateTime.UtcNow;
            user.SessionsValidFrom = new DateTime(now.Ticks - (now.Ticks % TimeSpan.TicksPerMillisecond), DateTimeKind.Utc);
        }

        private static string GenerateSecureToken()
        {
            // Generate a cryptographically secure random token
            var tokenBytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(tokenBytes);
            }
            return Convert.ToBase64String(tokenBytes);
        }

        private static string HashResetToken(string token) =>
            Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token)));

        private static bool IsAccountLocked(User user)
        {
            // Check if account is locked and if the lockout period has expired
            if (user.LockedUntil.HasValue && user.LockedUntil > DateTime.UtcNow)
            {
                return true; // Still locked
            }
            else if (user.LockedUntil.HasValue && user.LockedUntil <= DateTime.UtcNow)
            {
                // Lockout period has expired, reset lockout status
                user.LockedUntil = null;
                user.FailedLoginAttempts = 0;
                return false;
            }

            return false; // Not locked
        }

        private async Task IncrementFailedLoginAttemptsAsync(User user)
        {
            user.FailedLoginAttempts++;

            // Check if we should lock the account
            if (user.FailedLoginAttempts >= _maxFailedAttempts)
            {
                user.LockedUntil = DateTime.UtcNow.AddMinutes(_lockoutDurationMinutes);
                _logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.AccountLocked,
                    "Account locked for user {UserId} after {FailedAttempts} failed attempts. Lockout until {LockedUntil}",
                    user.Id,
                    user.FailedLoginAttempts,
                    user.LockedUntil
                );
            }

            await _userRepository.UpdateAsync(user);
        }

        private async Task ResetFailedLoginAttemptsAsync(User user)
        {
            user.FailedLoginAttempts = 0;
            user.LockedUntil = null;
            await _userRepository.UpdateAsync(user);
        }

        private bool IsPasswordExpired(User user)
        {
            // If password last changed date is not set, consider it as never expired
            if (!user.PasswordLastChangedAt.HasValue)
                return false;

            // Check if password has expired based on configuration
            var passwordAge = DateTime.UtcNow - user.PasswordLastChangedAt.Value;
            return passwordAge.TotalDays >= _passwordExpirationDays;
        }

        #endregion
    }
}
