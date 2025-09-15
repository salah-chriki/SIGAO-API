using System;
using System.Threading.Tasks;
using Moq;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Models;
using sigao.api.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Xunit;

namespace sigao.api.Tests
{
    public class PasswordResetTests
    {
        private readonly Mock<IUserRepository> _mockUserRepository;
        private readonly Mock<IPasswordService> _mockPasswordService;
        private readonly Mock<IJwtService> _mockJwtService;
        private readonly Mock<IEmailService> _mockEmailService;
        private readonly Mock<ILogger<AuthenticationService>> _mockLogger;
        private readonly Mock<IConfiguration> _mockConfiguration;
        private readonly Mock<IConfigurationSection> _mockConfigurationSection;
        private readonly AuthenticationService _authenticationService;

        public PasswordResetTests()
        {
            _mockUserRepository = new Mock<IUserRepository>();
            _mockPasswordService = new Mock<IPasswordService>();
            _mockJwtService = new Mock<IJwtService>();
            _mockEmailService = new Mock<IEmailService>();
            _mockLogger = new Mock<ILogger<AuthenticationService>>();
            _mockConfiguration = new Mock<IConfiguration>();
            _mockConfigurationSection = new Mock<IConfigurationSection>();

            // Setup configuration section
            _mockConfiguration.Setup(c => c.GetSection("Authentication"))
                .Returns(_mockConfigurationSection.Object);
            _mockConfiguration.Setup(c => c.GetSection("Jwt"))
                .Returns(_mockConfigurationSection.Object);

            // Setup default configuration values using the section
            _mockConfigurationSection.Setup(c => c["MaxFailedAttempts"]).Returns("5");
            _mockConfigurationSection.Setup(c => c["LockoutDurationMinutes"]).Returns("15");
            _mockConfigurationSection.Setup(c => c["PasswordExpirationDays"]).Returns("90");
            _mockConfigurationSection.Setup(c => c["PasswordExpirationWarningDays"]).Returns("7");
            _mockConfigurationSection.Setup(c => c["ExpirationHours"]).Returns("24");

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
        public async Task RequestPasswordResetAsync_WithValidEmail_ShouldGenerateTokenAndSendEmail()
        {
            // Arrange
            var email = "test@example.com";
            var user = new User
            {
                Id = "1",
                Email = email,
                IsActive = true
            };

            _mockUserRepository.Setup(r => r.GetByEmailAsync(email))
                .ReturnsAsync(user);

            _mockEmailService.Setup(e => e.SendPasswordResetEmailAsync(email, It.IsAny<string>()))
                .Returns(Task.CompletedTask);

            // Act
            await _authenticationService.RequestPasswordResetAsync(email);

            // Assert
            _mockUserRepository.Verify(r => r.UpdateAsync(It.Is<User>(u => 
                !string.IsNullOrEmpty(u.PasswordResetToken) && 
                u.PasswordResetTokenExpiry.HasValue)), Times.Once);
            _mockEmailService.Verify(e => e.SendPasswordResetEmailAsync(email, It.IsAny<string>()), Times.Once);
        }

        [Fact]
        public async Task RequestPasswordResetAsync_WithNonExistentEmail_ShouldNotThrowException()
        {
            // Arrange
            var email = "nonexistent@example.com";

            _mockUserRepository.Setup(r => r.GetByEmailAsync(email))
                .ReturnsAsync((User?)null);

            // Act & Assert
            var exception = await Record.ExceptionAsync(() => _authenticationService.RequestPasswordResetAsync(email));
            Assert.Null(exception);
        }

        [Fact]
        public async Task ResetPasswordWithTokenAsync_WithValidToken_ShouldResetPassword()
        {
            // Arrange
            var token = "validToken";
            var newPassword = "newPassword123";
            var user = new User
            {
                Id = "1",
                Email = "test@example.com",
                PasswordHash = "oldHashedPassword",
                PasswordResetToken = token,
                PasswordResetTokenExpiry = DateTime.UtcNow.AddHours(1)
            };

            var allUsers = new[] { user };

            _mockUserRepository.Setup(r => r.GetAllAsync())
                .ReturnsAsync(allUsers);

            _mockPasswordService.Setup(p => p.ValidatePasswordComplexity(newPassword))
                .Returns(true);

            _mockPasswordService.Setup(p => p.HashPassword(newPassword))
                .Returns("newHashedPassword");

            _mockPasswordService.Setup(p => p.VerifyPassword(newPassword, user.PasswordHash))
                .Returns(false); // New password is different from old

            // Act
            var result = await _authenticationService.ResetPasswordWithTokenAsync(token, newPassword);

            // Assert
            Assert.True(result);
            Assert.Equal("newHashedPassword", user.PasswordHash);
            Assert.Null(user.PasswordResetToken);
            Assert.Null(user.PasswordResetTokenExpiry);
            _mockUserRepository.Verify(r => r.UpdateAsync(user), Times.Once);
        }

        [Fact]
        public async Task ResetPasswordWithTokenAsync_WithExpiredToken_ShouldReturnFalse()
        {
            // Arrange
            var token = "expiredToken";
            var newPassword = "newPassword123";
            var user = new User
            {
                Id = "1",
                Email = "test@example.com",
                PasswordHash = "oldHashedPassword",
                PasswordResetToken = token,
                PasswordResetTokenExpiry = DateTime.UtcNow.AddHours(-1) // Expired
            };

            var allUsers = new[] { user };

            _mockUserRepository.Setup(r => r.GetAllAsync())
                .ReturnsAsync(allUsers);

            // Act
            var result = await _authenticationService.ResetPasswordWithTokenAsync(token, newPassword);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task ResetPasswordWithTokenAsync_WithInvalidToken_ShouldReturnFalse()
        {
            // Arrange
            var token = "invalidToken";
            var newPassword = "newPassword123";
            var user = new User
            {
                Id = "1",
                Email = "test@example.com",
                PasswordHash = "oldHashedPassword",
                PasswordResetToken = "validToken", // Different token
                PasswordResetTokenExpiry = DateTime.UtcNow.AddHours(1)
            };

            var allUsers = new[] { user };

            _mockUserRepository.Setup(r => r.GetAllAsync())
                .ReturnsAsync(allUsers);

            // Act
            var result = await _authenticationService.ResetPasswordWithTokenAsync(token, newPassword);

            // Assert
            Assert.False(result);
        }
    }
}