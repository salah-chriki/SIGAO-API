using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Services;
using Xunit;

namespace sigao.api.tests
{
    public class AuthenticationServiceTests
    {
        private readonly Mock<IUserRepository> _mockUserRepository;
        private readonly Mock<IPasswordService> _mockPasswordService;
        private readonly Mock<IJwtService> _mockJwtService;
        private readonly Mock<ILogger<AuthenticationService>> _mockLogger;
        private readonly IConfiguration _configuration;
        private readonly AuthenticationService _authenticationService;
        private readonly User _testUser;
        private readonly UserDto _testUserDto;

        public AuthenticationServiceTests()
        {
            _mockUserRepository = new Mock<IUserRepository>();
            _mockPasswordService = new Mock<IPasswordService>();
            _mockJwtService = new Mock<IJwtService>();
            _mockLogger = new Mock<ILogger<AuthenticationService>>();

            // Create test configuration
            var configurationBuilder = new ConfigurationBuilder();
            configurationBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Authentication:MaxFailedAttempts"] = "5",
                ["Authentication:LockoutDurationMinutes"] = "15",
                ["Jwt:ExpirationMinutes"] = "30"
            });
            _configuration = configurationBuilder.Build();

            _authenticationService = new AuthenticationService(
                _mockUserRepository.Object,
                _mockPasswordService.Object,
                _mockJwtService.Object,
                _mockLogger.Object,
                _configuration);

            // Create test user
            _testUser = new User
            {
                Id = "test-user-id",
                Email = "test@example.com",
                FullName = "Test User",
                PasswordHash = "hashed-password",
                Role = "Admin",
                IsActive = true,
                DivisionId = "test-division-id",
                FailedLoginAttempts = 0,
                LockedUntil = null,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _testUserDto = new UserDto
            {
                Id = "test-user-id",
                Email = "test@example.com",
                FullName = "Test User",
                Role = "Admin",
                IsActive = true,
                DivisionId = "test-division-id",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }

        #region AuthenticateAsync Tests

        [Fact]
        public async Task AuthenticateAsync_WithValidCredentials_ShouldReturnAuthenticationResponse()
        {
            // Arrange
            var request = new AuthenticationRequest
            {
                Email = "test@example.com",
                Password = "password123"
            };

            _mockUserRepository.Setup(x => x.GetByEmailAsync(request.Email))
                .ReturnsAsync(_testUser);
            _mockPasswordService.Setup(x => x.VerifyPassword(request.Password, _testUser.PasswordHash))
                .Returns(true);
            _mockJwtService.Setup(x => x.GenerateToken(It.IsAny<UserDto>()))
                .Returns("jwt-token");

            // Act
            var result = await _authenticationService.AuthenticateAsync(request);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("jwt-token", result.Token);
            Assert.Equal(_testUser.Email, result.User.Email);
            Assert.True(result.ExpiresAt > DateTime.UtcNow);

            _mockUserRepository.Verify(x => x.UpdateAsync(It.IsAny<User>()), Times.Once);
        }

        [Fact]
        public async Task AuthenticateAsync_WithNonExistentUser_ShouldThrowUnauthorizedAccessException()
        {
            // Arrange
            var request = new AuthenticationRequest
            {
                Email = "nonexistent@example.com",
                Password = "password123"
            };

            _mockUserRepository.Setup(x => x.GetByEmailAsync(request.Email))
                .ReturnsAsync((User?)null);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _authenticationService.AuthenticateAsync(request));
            
            Assert.Equal("Invalid email or password", exception.Message);
        }

        [Fact]
        public async Task AuthenticateAsync_WithInactiveUser_ShouldThrowUnauthorizedAccessException()
        {
            // Arrange
            var request = new AuthenticationRequest
            {
                Email = "test@example.com",
                Password = "password123"
            };

            var inactiveUser = new User
            {
                Id = "test-user-id",
                Email = "test@example.com",
                IsActive = false,
                PasswordHash = "hashed-password"
            };

            _mockUserRepository.Setup(x => x.GetByEmailAsync(request.Email))
                .ReturnsAsync(inactiveUser);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _authenticationService.AuthenticateAsync(request));
            
            Assert.Equal("User account is inactive", exception.Message);
        }

        [Fact]
        public async Task AuthenticateAsync_WithLockedAccount_ShouldThrowUnauthorizedAccessException()
        {
            // Arrange
            var request = new AuthenticationRequest
            {
                Email = "test@example.com",
                Password = "password123"
            };

            var lockedUser = new User
            {
                Id = "test-user-id",
                Email = "test@example.com",
                IsActive = true,
                PasswordHash = "hashed-password",
                FailedLoginAttempts = 5,
                LockedUntil = DateTime.UtcNow.AddMinutes(10)
            };

            _mockUserRepository.Setup(x => x.GetByEmailAsync(request.Email))
                .ReturnsAsync(lockedUser);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _authenticationService.AuthenticateAsync(request));
            
            Assert.Equal("Account is temporarily locked due to multiple failed login attempts", exception.Message);
        }

        [Fact]
        public async Task AuthenticateAsync_WithInvalidPassword_ShouldIncrementFailedAttemptsAndThrow()
        {
            // Arrange
            var request = new AuthenticationRequest
            {
                Email = "test@example.com",
                Password = "wrong-password"
            };

            _mockUserRepository.Setup(x => x.GetByEmailAsync(request.Email))
                .ReturnsAsync(_testUser);
            _mockPasswordService.Setup(x => x.VerifyPassword(request.Password, _testUser.PasswordHash))
                .Returns(false);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _authenticationService.AuthenticateAsync(request));
            
            Assert.Equal("Invalid email or password", exception.Message);
            _mockUserRepository.Verify(x => x.UpdateAsync(It.Is<User>(u => u.FailedLoginAttempts == 1)), Times.Once);
        }

        [Fact]
        public async Task AuthenticateAsync_WithMaxFailedAttempts_ShouldLockAccount()
        {
            // Arrange
            var request = new AuthenticationRequest
            {
                Email = "test@example.com",
                Password = "wrong-password"
            };

            var userWithFailedAttempts = new User
            {
                Id = "test-user-id",
                Email = "test@example.com",
                IsActive = true,
                PasswordHash = "hashed-password",
                FailedLoginAttempts = 4 // One less than max
            };

            _mockUserRepository.Setup(x => x.GetByEmailAsync(request.Email))
                .ReturnsAsync(userWithFailedAttempts);
            _mockPasswordService.Setup(x => x.VerifyPassword(request.Password, userWithFailedAttempts.PasswordHash))
                .Returns(false);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _authenticationService.AuthenticateAsync(request));
            
            Assert.Equal("Invalid email or password", exception.Message);
            _mockUserRepository.Verify(x => x.UpdateAsync(It.Is<User>(u => 
                u.FailedLoginAttempts == 5 && u.LockedUntil != null)), Times.Once);
        }

        [Fact]
        public async Task AuthenticateAsync_WithSuccessfulLogin_ShouldResetFailedAttempts()
        {
            // Arrange
            var request = new AuthenticationRequest
            {
                Email = "test@example.com",
                Password = "password123"
            };

            var userWithFailedAttempts = new User
            {
                Id = "test-user-id",
                Email = "test@example.com",
                FullName = "Test User",
                IsActive = true,
                PasswordHash = "hashed-password",
                Role = "Admin",
                FailedLoginAttempts = 3,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _mockUserRepository.Setup(x => x.GetByEmailAsync(request.Email))
                .ReturnsAsync(userWithFailedAttempts);
            _mockPasswordService.Setup(x => x.VerifyPassword(request.Password, userWithFailedAttempts.PasswordHash))
                .Returns(true);
            _mockJwtService.Setup(x => x.GenerateToken(It.IsAny<UserDto>()))
                .Returns("jwt-token");

            // Act
            var result = await _authenticationService.AuthenticateAsync(request);

            // Assert
            Assert.NotNull(result);
            _mockUserRepository.Verify(x => x.UpdateAsync(It.Is<User>(u => u.FailedLoginAttempts == 0)), Times.AtLeastOnce);
        }

        #endregion

        #region ValidateTokenAsync Tests

        [Fact]
        public async Task ValidateTokenAsync_WithValidToken_ShouldReturnTrue()
        {
            // Arrange
            var token = "valid-jwt-token";
            var claimsPrincipal = new System.Security.Claims.ClaimsPrincipal(
                new System.Security.Claims.ClaimsIdentity(new[]
                {
                    new System.Security.Claims.Claim("sub", "test-user-id")
                }));

            _mockJwtService.Setup(x => x.IsTokenExpired(token)).Returns(false);
            _mockJwtService.Setup(x => x.ValidateToken(token)).Returns(claimsPrincipal);
            _mockUserRepository.Setup(x => x.GetByIdAsync("test-user-id")).ReturnsAsync(_testUser);

            // Act
            var result = await _authenticationService.ValidateTokenAsync(token);

            // Assert
            Assert.True(result);
        }

        [Fact]
        public async Task ValidateTokenAsync_WithExpiredToken_ShouldReturnFalse()
        {
            // Arrange
            var token = "expired-jwt-token";
            _mockJwtService.Setup(x => x.IsTokenExpired(token)).Returns(true);

            // Act
            var result = await _authenticationService.ValidateTokenAsync(token);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task ValidateTokenAsync_WithInvalidToken_ShouldReturnFalse()
        {
            // Arrange
            var token = "invalid-jwt-token";
            _mockJwtService.Setup(x => x.IsTokenExpired(token)).Returns(false);
            _mockJwtService.Setup(x => x.ValidateToken(token)).Returns((System.Security.Claims.ClaimsPrincipal?)null);

            // Act
            var result = await _authenticationService.ValidateTokenAsync(token);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task ValidateTokenAsync_WithInactiveUser_ShouldReturnFalse()
        {
            // Arrange
            var token = "valid-jwt-token";
            var claimsPrincipal = new System.Security.Claims.ClaimsPrincipal(
                new System.Security.Claims.ClaimsIdentity(new[]
                {
                    new System.Security.Claims.Claim("sub", "test-user-id")
                }));

            var inactiveUser = new User
            {
                Id = "test-user-id",
                IsActive = false
            };

            _mockJwtService.Setup(x => x.IsTokenExpired(token)).Returns(false);
            _mockJwtService.Setup(x => x.ValidateToken(token)).Returns(claimsPrincipal);
            _mockUserRepository.Setup(x => x.GetByIdAsync("test-user-id")).ReturnsAsync(inactiveUser);

            // Act
            var result = await _authenticationService.ValidateTokenAsync(token);

            // Assert
            Assert.False(result);
        }

        #endregion

        #region ChangePasswordAsync Tests

        [Fact]
        public async Task ChangePasswordAsync_WithValidRequest_ShouldReturnTrue()
        {
            // Arrange
            var userId = "test-user-id";
            var request = new ChangePasswordRequest
            {
                CurrentPassword = "current-password",
                NewPassword = "new-password123"
            };

            _mockUserRepository.Setup(x => x.GetByIdAsync(userId)).ReturnsAsync(_testUser);
            _mockPasswordService.Setup(x => x.VerifyPassword(request.CurrentPassword, _testUser.PasswordHash))
                .Returns(true);
            _mockPasswordService.Setup(x => x.ValidatePasswordComplexity(request.NewPassword))
                .Returns(true);
            _mockPasswordService.Setup(x => x.HashPassword(request.NewPassword))
                .Returns("new-hashed-password");

            // Act
            var result = await _authenticationService.ChangePasswordAsync(userId, request);

            // Assert
            Assert.True(result);
            _mockUserRepository.Verify(x => x.UpdateAsync(It.Is<User>(u => u.PasswordHash == "new-hashed-password")), Times.Once);
        }

        [Fact]
        public async Task ChangePasswordAsync_WithNonExistentUser_ShouldReturnFalse()
        {
            // Arrange
            var userId = "non-existent-user-id";
            var request = new ChangePasswordRequest
            {
                CurrentPassword = "current-password",
                NewPassword = "new-password123"
            };

            _mockUserRepository.Setup(x => x.GetByIdAsync(userId)).ReturnsAsync((User?)null);

            // Act
            var result = await _authenticationService.ChangePasswordAsync(userId, request);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task ChangePasswordAsync_WithInvalidCurrentPassword_ShouldReturnFalse()
        {
            // Arrange
            var userId = "test-user-id";
            var request = new ChangePasswordRequest
            {
                CurrentPassword = "wrong-current-password",
                NewPassword = "new-password123"
            };

            _mockUserRepository.Setup(x => x.GetByIdAsync(userId)).ReturnsAsync(_testUser);
            _mockPasswordService.Setup(x => x.VerifyPassword(request.CurrentPassword, _testUser.PasswordHash))
                .Returns(false);

            // Act
            var result = await _authenticationService.ChangePasswordAsync(userId, request);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task ChangePasswordAsync_WithWeakNewPassword_ShouldThrowArgumentException()
        {
            // Arrange
            var userId = "test-user-id";
            var request = new ChangePasswordRequest
            {
                CurrentPassword = "current-password",
                NewPassword = "weak"
            };

            _mockUserRepository.Setup(x => x.GetByIdAsync(userId)).ReturnsAsync(_testUser);
            _mockPasswordService.Setup(x => x.VerifyPassword(request.CurrentPassword, _testUser.PasswordHash))
                .Returns(true);
            _mockPasswordService.Setup(x => x.ValidatePasswordComplexity(request.NewPassword))
                .Returns(false);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentException>(
                () => _authenticationService.ChangePasswordAsync(userId, request));
            
            Assert.Equal("New password does not meet complexity requirements", exception.Message);
        }

        #endregion

        #region CreateUserAsync Tests

        [Fact]
        public async Task CreateUserAsync_WithValidRequest_ShouldReturnUserId()
        {
            // Arrange
            var request = new CreateUserRequest
            {
                Email = "newuser@example.com",
                Password = "password123",
                FullName = "New User",
                Role = "User",
                DivisionId = "division-id"
            };

            _mockUserRepository.Setup(x => x.GetByEmailAsync(request.Email))
                .ReturnsAsync((User?)null);
            _mockPasswordService.Setup(x => x.ValidatePasswordComplexity(request.Password))
                .Returns(true);
            _mockPasswordService.Setup(x => x.HashPassword(request.Password))
                .Returns("hashed-password");
            _mockUserRepository.Setup(x => x.AddAsync(It.IsAny<User>()))
                .ReturnsAsync((User user) => user);

            // Act
            var result = await _authenticationService.CreateUserAsync(request);

            // Assert
            Assert.NotNull(result);
            Assert.NotEmpty(result);
            _mockUserRepository.Verify(x => x.AddAsync(It.Is<User>(u => 
                u.Email == request.Email && 
                u.FullName == request.FullName && 
                u.Role == request.Role &&
                u.IsActive == true)), Times.Once);
        }

        [Fact]
        public async Task CreateUserAsync_WithExistingEmail_ShouldThrowInvalidOperationException()
        {
            // Arrange
            var request = new CreateUserRequest
            {
                Email = "existing@example.com",
                Password = "password123",
                FullName = "New User",
                Role = "User"
            };

            _mockUserRepository.Setup(x => x.GetByEmailAsync(request.Email))
                .ReturnsAsync(_testUser);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => _authenticationService.CreateUserAsync(request));
            
            Assert.Equal("User with this email already exists", exception.Message);
        }

        [Fact]
        public async Task CreateUserAsync_WithWeakPassword_ShouldThrowArgumentException()
        {
            // Arrange
            var request = new CreateUserRequest
            {
                Email = "newuser@example.com",
                Password = "weak",
                FullName = "New User",
                Role = "User"
            };

            _mockUserRepository.Setup(x => x.GetByEmailAsync(request.Email))
                .ReturnsAsync((User?)null);
            _mockPasswordService.Setup(x => x.ValidatePasswordComplexity(request.Password))
                .Returns(false);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentException>(
                () => _authenticationService.CreateUserAsync(request));
            
            Assert.Equal("Password does not meet complexity requirements", exception.Message);
        }

        #endregion

        #region ResetPasswordAsync Tests

        [Fact]
        public async Task ResetPasswordAsync_WithValidRequest_ShouldReturnTrue()
        {
            // Arrange
            var userId = "test-user-id";
            var newPassword = "new-password123";

            _mockUserRepository.Setup(x => x.GetByIdAsync(userId)).ReturnsAsync(_testUser);
            _mockPasswordService.Setup(x => x.ValidatePasswordComplexity(newPassword))
                .Returns(true);
            _mockPasswordService.Setup(x => x.HashPassword(newPassword))
                .Returns("new-hashed-password");

            // Act
            var result = await _authenticationService.ResetPasswordAsync(userId, newPassword);

            // Assert
            Assert.True(result);
            _mockUserRepository.Verify(x => x.UpdateAsync(It.Is<User>(u => 
                u.PasswordHash == "new-hashed-password" &&
                u.FailedLoginAttempts == 0 &&
                u.LockedUntil == null)), Times.Once);
        }

        [Fact]
        public async Task ResetPasswordAsync_WithNonExistentUser_ShouldReturnFalse()
        {
            // Arrange
            var userId = "non-existent-user-id";
            var newPassword = "new-password123";

            _mockUserRepository.Setup(x => x.GetByIdAsync(userId)).ReturnsAsync((User?)null);

            // Act
            var result = await _authenticationService.ResetPasswordAsync(userId, newPassword);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task ResetPasswordAsync_WithWeakPassword_ShouldThrowArgumentException()
        {
            // Arrange
            var userId = "test-user-id";
            var newPassword = "weak";

            _mockUserRepository.Setup(x => x.GetByIdAsync(userId)).ReturnsAsync(_testUser);
            _mockPasswordService.Setup(x => x.ValidatePasswordComplexity(newPassword))
                .Returns(false);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentException>(
                () => _authenticationService.ResetPasswordAsync(userId, newPassword));
            
            Assert.Equal("New password does not meet complexity requirements", exception.Message);
        }

        #endregion

        #region LogoutAsync Tests

        [Fact]
        public async Task LogoutAsync_WithValidUserId_ShouldCompleteSuccessfully()
        {
            // Arrange
            var userId = "test-user-id";
            _mockUserRepository.Setup(x => x.GetByIdAsync(userId)).ReturnsAsync(_testUser);

            // Act
            await _authenticationService.LogoutAsync(userId);

            // Assert - No exception should be thrown
            // In JWT-based systems, logout is typically handled client-side
            Assert.True(true);
        }

        [Fact]
        public async Task LogoutAsync_WithNonExistentUser_ShouldCompleteSuccessfully()
        {
            // Arrange
            var userId = "non-existent-user-id";
            _mockUserRepository.Setup(x => x.GetByIdAsync(userId)).ReturnsAsync((User?)null);

            // Act
            await _authenticationService.LogoutAsync(userId);

            // Assert - No exception should be thrown
            Assert.True(true);
        }

        #endregion
    }
}