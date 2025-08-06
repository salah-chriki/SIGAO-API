using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using Serilog;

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

        public AuthController(
            IAuthenticationService authenticationService,
            IUserService userService,
            ILogger<AuthController> logger,
            IUserRepository userRepository,
            IPasswordService passwordService)
        {
            _authenticationService = authenticationService;
            _userService = userService;
            _logger = logger;
            _userRepository = userRepository;
            _passwordService = passwordService;
        }

        /// <summary>
        /// Authenticates a user with email and password
        /// </summary>
        /// <param name="request">Login credentials</param>
        /// <returns>JWT token and user information</returns>
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] AuthenticationRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("Login attempt with invalid model state for email: {Email}", request?.Email);
                    return BadRequest(ModelState);
                }

                var response = await _authenticationService.AuthenticateAsync(request);
                
                _logger.LogInformation("User {Email} logged in successfully", request.Email);
                return Ok(response);
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning("Login failed for email {Email}: {Message}", request?.Email, ex.Message);
                return Unauthorized(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning("Login failed due to validation error for email {Email}: {Message}", request?.Email, ex.Message);
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during login for email: {Email}", request?.Email);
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
                
                _logger.LogInformation("User {UserId} logged out successfully", userId);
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
        /// Creates a new user account (Admin only)
        /// </summary>
        /// <param name="request">User creation details</param>
        /// <returns>Created user information</returns>
        [HttpPost("create-user")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("User creation attempt with invalid model state for email: {Email}", request?.Email);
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

                _logger.LogInformation("User {Email} created successfully by admin {AdminUserId}", request.Email, adminUserId);
                return CreatedAtAction(nameof(GetUser), new { id = userId }, userDto);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning("User creation failed for email {Email}: {Message}", request?.Email, ex.Message);
                return Conflict(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning("User creation failed due to validation error for email {Email}: {Message}", request?.Email, ex.Message);
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during user creation for email: {Email}", request?.Email);
                return StatusCode(500, new { message = "An unexpected error occurred during user creation" });
            }
        }

        /// <summary>
        /// Resets a user's password (Admin only)
        /// </summary>
        /// <param name="request">User ID and new password</param>
        /// <returns>Success response</returns>
        [HttpPost("reset-password")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("Password reset attempt with invalid model state for user: {UserId}", request?.UserId);
                    return BadRequest(ModelState);
                }

                var adminUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var success = await _authenticationService.ResetPasswordAsync(request.UserId, request.NewPassword);
                
                if (!success)
                {
                    _logger.LogWarning("Password reset failed for user {UserId} - user not found", request.UserId);
                    return NotFound(new { message = "User not found" });
                }

                _logger.LogInformation("Password reset successfully for user {UserId} by admin {AdminUserId}", request.UserId, adminUserId);
                return Ok(new { message = "Password reset successfully" });
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning("Password reset failed due to validation error for user {UserId}: {Message}", request?.UserId, ex.Message);
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during password reset for user: {UserId}", request?.UserId);
                return StatusCode(500, new { message = "An unexpected error occurred during password reset" });
            }
        }

        /// <summary>
        /// Gets user details by ID (used for CreatedAtAction)
        /// </summary>
        /// <param name="id">User ID</param>
        /// <returns>User details</returns>
        [HttpGet("user/{id}")]
        [Authorize]
        private async Task<IActionResult> GetUser(string id)
        {
            try
            {
                var userDto = await _userService.GetByIdWithDetailsAsync(id);
                if (userDto == null)
                    return NotFound();
                
                return Ok(userDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving user {UserId}", id);
                return StatusCode(500, new { message = "An error occurred while retrieving user details" });
            }
        }

        /// <summary>
        /// Gets the current authenticated user's information
        /// </summary>
        /// <returns>Current user details without password</returns>
        [HttpGet("/users/me")]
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
        // [HttpGet("validate")]
        // [Authorize]
        // public async Task<IActionResult> ValidateToken()
        // {
        //     try
        //     {
        //         var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        //         var email = User.FindFirst(ClaimTypes.Email)?.Value;
        //         var role = User.FindFirst(ClaimTypes.Role)?.Value;

        //         if (string.IsNullOrEmpty(userId))
        //         {
        //             return BadRequest(new { message = "Invalid token" });
        //         }

        //         // Get current user details with division information
        //         var userDto = await _userService.GetByIdWithDetailsAsync(userId);
        //         if (userDto == null)
        //         {
        //             return Unauthorized(new { message = "User not found" });
        //         }

        //         return Ok(new 
        //         { 
        //             valid = true,
        //             user = userDto
        //         });
        //     }
        //     catch (Exception ex)
        //     {
        //         _logger.LogError(ex, "Error during token validation");
        //         return StatusCode(500, new { message = "An error occurred during token validation" });
        //     }
        // }

        /// <summary>
        /// Debug endpoint to check user data and password hash
        /// </summary>
        [HttpGet("debug/{email}")]
        public async Task<IActionResult> DebugUser(string email)
        {
            try
            {
                var user = await _userRepository.GetByEmailAsync(email);
                if (user == null)
                {
                    return NotFound($"User with email {email} not found");
                }

                // Test password verification
                var testPassword = "TempPass123!";
                var isPasswordValid = _passwordService.VerifyPassword(testPassword, user.PasswordHash);
                
                // Generate a fresh hash for comparison
                var freshHash = _passwordService.HashPassword(testPassword);
                var freshHashValid = _passwordService.VerifyPassword(testPassword, freshHash);

                return Ok(new
                {
                    user.Id,
                    user.Email,
                    user.FullName,
                    user.IsActive,
                    user.FailedLoginAttempts,
                    user.LastLoginAt,
                    user.LockedUntil,
                    PasswordHashExists = !string.IsNullOrEmpty(user.PasswordHash),
                    PasswordHashLength = user.PasswordHash?.Length ?? 0,
                    PasswordHashPrefix = user.PasswordHash?.Substring(0, Math.Min(10, user.PasswordHash?.Length ?? 0)),
                    TestPasswordValid = isPasswordValid,
                    FreshHash = freshHash,
                    FreshHashValid = freshHashValid,
                    SqlUpdateStatement = $"UPDATE Users SET PasswordHash = '{freshHash}', FailedLoginAttempts = 0, LockedUntil = NULL, UpdatedAt = GETUTCDATE() WHERE Email = '{email}';"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in debug endpoint");
                return StatusCode(500, ex.Message);
            }
        }

        /// <summary>
        /// Fix admin password by properly hashing it (temporary endpoint)
        /// </summary>
        [HttpPost("fix-admin-password")]
        public async Task<IActionResult> FixAdminPassword()
        {
            try
            {
                var adminEmail = "admin@onssa.gov.ma";
                var user = await _userRepository.GetByEmailAsync(adminEmail);
                if (user == null)
                {
                    return NotFound($"Admin user with email {adminEmail} not found");
                }

                // Hash the password properly
                var password = "TempPass123!";
                var hashedPassword = _passwordService.HashPassword(password);

                // Update the user's password hash
                user.PasswordHash = hashedPassword;
                user.UpdatedAt = DateTime.UtcNow;
                user.FailedLoginAttempts = 0; // Reset failed attempts
                user.LockedUntil = null; // Remove any lockout

                await _userRepository.UpdateAsync(user);

                _logger.LogInformation("Admin password fixed for user: {Email}", adminEmail);

                return Ok(new
                {
                    message = "Admin password has been fixed",
                    email = adminEmail,
                    passwordHashLength = hashedPassword.Length,
                    passwordHashPrefix = hashedPassword.Substring(0, Math.Min(10, hashedPassword.Length))
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fixing admin password");
                return StatusCode(500, new { message = "Error fixing admin password", error = ex.Message });
            }
        }

        /// <summary>
        /// Generate password hashes for multiple passwords (utility endpoint)
        /// </summary>
        [HttpPost("generate-hashes")]
        public IActionResult GenerateHashes([FromBody] string[] passwords)
        {
            try
            {
                var results = new List<object>();
                
                foreach (var password in passwords)
                {
                    var hash = _passwordService.HashPassword(password);
                    var isValid = _passwordService.VerifyPassword(password, hash);
                    
                    results.Add(new
                    {
                        password = password,
                        hash = hash,
                        hashLength = hash.Length,
                        verified = isValid,
                        sqlUpdate = $"UPDATE Users SET PasswordHash = '{hash}', FailedLoginAttempts = 0, LockedUntil = NULL, UpdatedAt = GETUTCDATE() WHERE Email = '[USER_EMAIL]';"
                    });
                }

                return Ok(new
                {
                    message = "Password hashes generated successfully",
                    results = results
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating password hashes");
                return StatusCode(500, new { message = "Error generating password hashes", error = ex.Message });
            }
        }

        /// <summary>
        /// Fix all users with corrupted password hashes
        /// </summary>
        [HttpPost("fix-all-users")]
        public async Task<IActionResult> FixAllUsers()
        {
            try
            {
                // Get all users
                var allUsers = await _userRepository.GetAllAsync();
                var fixedUsers = new List<object>();
                var errors = new List<object>();

                foreach (var user in allUsers)
                {
                    try
                    {
                        // Check if password hash is valid
                        var testPassword = user.Email == "admin@onssa.gov.ma" ? "TempPass123!" : "DefaultPass123!";
                        
                        // Test current hash
                        var isCurrentHashValid = !string.IsNullOrEmpty(user.PasswordHash) && 
                                               user.PasswordHash.Length >= 60 && 
                                               _passwordService.VerifyPassword(testPassword, user.PasswordHash);

                        if (!isCurrentHashValid)
                        {
                            // Generate new hash
                            var newHash = _passwordService.HashPassword(testPassword);
                            
                            // Update user
                            user.PasswordHash = newHash;
                            user.FailedLoginAttempts = 0;
                            user.LockedUntil = null;
                            user.UpdatedAt = DateTime.UtcNow;
                            
                            await _userRepository.UpdateAsync(user);
                            
                            fixedUsers.Add(new
                            {
                                email = user.Email,
                                password = testPassword,
                                status = "Fixed",
                                hashLength = newHash.Length
                            });
                            
                            _logger.LogInformation("Fixed password for user: {Email}", user.Email);
                        }
                        else
                        {
                            fixedUsers.Add(new
                            {
                                email = user.Email,
                                password = "Not changed",
                                status = "Already valid",
                                hashLength = user.PasswordHash.Length
                            });
                        }
                    }
                    catch (Exception userEx)
                    {
                        errors.Add(new
                        {
                            email = user.Email,
                            error = userEx.Message
                        });
                        _logger.LogError(userEx, "Error fixing password for user: {Email}", user.Email);
                    }
                }

                return Ok(new
                {
                    message = "User password fix completed",
                    totalUsers = allUsers.Count(),
                    fixedUsers = fixedUsers,
                    errors = errors
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fixing all users");
                return StatusCode(500, new { message = "Error fixing all users", error = ex.Message });
            }
        }
    }
}