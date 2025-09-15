using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Models;
using sigao.api.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace sigao.api.Tests
{
    public class AuthenticationServiceTests
    {
        private readonly Mock<IUserRepository> _mockUserRepository;
        private readonly Mock<IPasswordService> _mockPasswordService;
        private readonly Mock<IJwtService> _mockJwtService;
        private readonly Mock<IEmailService> _mockEmailService;
        private readonly Mock<ILogger<AuthenticationService>> _mockLogger;
        private readonly Mock<IConfiguration> _mockConfiguration;
        private readonly AuthenticationService _authenticationService;

        public AuthenticationServiceTests()
        {
            _mockUserRepository = new Mock<IUserRepository>();
            _mockPasswordService = new Mock<IPasswordService>();
            _mockJwtService = new Mock<IJwtService>();
            _mockEmailService = new Mock<IEmailService>();
            _mockLogger = new Mock<ILogger<AuthenticationService>>();
            _mockConfiguration = new Mock<IConfiguration>();

            // Setup default configuration values
            _mockConfiguration.Setup(c => c.GetValue<int>("Authentication:MaxFailedAttempts", It.IsAny<int>())).Returns(5);
            _mockConfiguration.Setup(c => c.GetValue<int>("Authentication:LockoutDurationMinutes", It.IsAny<int>())).Returns(15);
            _mockConfiguration.Setup(c => c.GetValue<int>("Authentication:PasswordExpirationDays", It.IsAny<int>())).Returns(90);
            _mockConfiguration.Setup(c => c.GetValue<int>("Authentication:PasswordExpirationWarningDays", It.IsAny<int>())).Returns(7);
            _mockConfiguration.Setup(c => c.GetValue<int>("Jwt:ExpirationHours", It.IsAny<int>())).Returns(24);

            _authenticationService = new AuthenticationService(
                _mockUserRepository.Object,
                _mockPasswordService.Object,
                _mockJwtService.Object,
                _mockLogger.Object,
                _mockConfiguration.Object,
                _mockEmailService.Object
            );
        }

        [Fact]
        public async Task AuthenticateAsync_WithExpiredPassword_ShouldThrowUnauthorizedAccessException()
        {
            // Arrange
            var request = new AuthenticationRequest
            {
                Email = "test@example.com",
                Password = "password123"
            };

            var user = new User
            {
                Id = "1",
                Email = "test@example.com",
                PasswordHash = "hashedPassword",
                IsActive = true,
                PasswordLastChangedAt = DateTime.UtcNow.AddDays(-100) // Expired password
            };

            _mockUserRepository.Setup(r => r.GetByEmailWithDetailsAsync(request.Email))
                .ReturnsAsync(user);

            _mockPasswordService.Setup(p => p.VerifyPassword(request.Password, user.PasswordHash))
                .Returns(true);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _authenticationService.AuthenticateAsync(request));

            Assert.Contains("Password has expired", exception.Message);
            
            // Verify that ForcePasswordChange flag is set
            _mockUserRepository.Verify(r => r.UpdateAsync(It.Is<User>(u => u.ForcePasswordChange == true)), Times.Once);
        }

        [Fact]
        public async Task AuthenticateAsync_WithValidPassword_ShouldReturnAuthenticationResponse()
        {
            // Arrange
            var request = new AuthenticationRequest
            {
                Email = "test@example.com",
                Password = "password123"
            };

            var user = new User
            {
                Id = "1",
                Email = "test@example.com",
                PasswordHash = "hashedPassword",
                IsActive = true,
                PasswordLastChangedAt = DateTime.UtcNow.AddDays(-30) // Valid password
            };

            var userDto = new UserDto
            {
                Id = "1",
                Email = "test@example.com",
                FullName = "Test User",
                Role = "User"
            };

            _mockUserRepository.Setup(r => r.GetByEmailWithDetailsAsync(request.Email))
                .ReturnsAsync(user);

            _mockPasswordService.Setup(p => p.VerifyPassword(request.Password, user.PasswordHash))
                .Returns(true);

            _mockJwtService.Setup(j => j.GenerateToken(userDto))
                .Returns("jwtToken");

            // Act
            var result = await _authenticationService.AuthenticateAsync(request);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("jwtToken", result.Token);
            _mockUserRepository.Verify(r => r.UpdateAsync(It.Is<User>(u => u.LastLoginAt.HasValue)), Times.Once);
        }

        [Fact]
        public async Task ChangePasswordAsync_WithValidRequest_ShouldUpdatePasswordLastChangedAt()
        {
            // Arrange
            var userId = "1";
            var request = new ChangePasswordRequest
            {
                CurrentPassword = "oldPassword",
                NewPassword = "newPassword123"
            };

            var user = new User
            {
                Id = userId,
                PasswordHash = "hashedOldPassword"
            };

            _mockUserRepository.Setup(r => r.GetByIdAsync(userId))
                .ReturnsAsync(user);

            _mockPasswordService.Setup(p => p.VerifyPassword(request.CurrentPassword, user.PasswordHash))
                .Returns(true);

            _mockPasswordService.Setup(p => p.ValidatePasswordComplexity(request.NewPassword))
                .Returns(true);

            _mockPasswordService.Setup(p => p.HashPassword(request.NewPassword))
                .Returns("hashedNewPassword");

            // Act
            var result = await _authenticationService.ChangePasswordAsync(userId, request);

            // Assert
            Assert.True(result);
            Assert.Equal("hashedNewPassword", user.PasswordHash);
            Assert.True(user.PasswordLastChangedAt.HasValue);
            Assert.False(user.ForcePasswordChange);
            _mockUserRepository.Verify(r => r.UpdateAsync(user), Times.Once);
        }

        [Fact]
        public async Task CreateUserAsync_WithValidRequest_ShouldSetPasswordLastChangedAt()
        {
            // Arrange
            var request = new CreateUserRequest
            {
                Email = "newuser@example.com",
                FullName = "New User",
                Password = "password123",
                Role = "User"
            };

            var newUser = new User
            {
                Id = "newUserId",
                Email = request.Email,
                FullName = request.FullName,
                PasswordHash = "hashedPassword",
                Role = request.Role
            };

            _mockUserRepository.Setup(r => r.GetByEmailAsync(request.Email))
                .ReturnsAsync((User)null); // No existing user

            _mockPasswordService.Setup(p => p.ValidatePasswordComplexity(request.Password))
                .Returns(true);

            _mockPasswordService.Setup(p => p.HashPassword(request.Password))
                .Returns("hashedPassword");

            _mockUserRepository.Setup(r => r.AddAsync(It.IsAny<User>()))
                .ReturnsAsync(newUser);

            // Act
            var result = await _authenticationService.CreateUserAsync(request);

            // Assert
            Assert.Equal("newUserId", result);
            _mockUserRepository.Verify(r => r.AddAsync(It.Is<User>(u => 
                u.PasswordLastChangedAt.HasValue && 
                u.PasswordHash == "hashedPassword")), Times.Once);
        }

        [Fact]
        public async Task ValidateTokenAsync_WithExpiredPassword_ShouldReturnFalse()
        {
            // Arrange
            var token = "validJwtToken";
            var userId = "1";
            
            var user = new User
            {
                Id = userId,
                IsActive = true,
                PasswordLastChangedAt = DateTime.UtcNow.AddDays(-100) // Expired password
            };

            _mockJwtService.Setup(j => j.IsTokenExpired(token))
                .Returns(false);

            _mockJwtService.Setup(j => j.ValidateToken(token))
                .Returns(new System.Security.Claims.ClaimsPrincipal(
                    new System.Security.Claims.ClaimsIdentity(new List<System.Security.Claims.Claim>
                    {
                        new System.Security.Claims.Claim("sub", userId)
                    })));

            _mockUserRepository.Setup(r => r.GetByIdAsync(userId))
                .ReturnsAsync(user);

            // Act
            var result = await _authenticationService.ValidateTokenAsync(token);

            // Assert
            Assert.False(result);
        }
    }
}