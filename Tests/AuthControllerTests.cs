using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using sigao.api.Controllers;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Models;
using System.Security.Claims;
using System.Threading.Tasks;
using Xunit;

namespace sigao.api.Tests
{
    public class AuthControllerTests
    {
        private readonly Mock<IAuthenticationService> _mockAuthenticationService;
        private readonly Mock<IUserService> _mockUserService;
        private readonly Mock<ILogger<AuthController>> _mockLogger;
        private readonly Mock<IUserRepository> _mockUserRepository;
        private readonly Mock<IPasswordService> _mockPasswordService;
        private readonly Mock<IConfiguration> _mockConfiguration;
        private readonly AuthController _authController;

        public AuthControllerTests()
        {
            _mockAuthenticationService = new Mock<IAuthenticationService>();
            _mockUserService = new Mock<IUserService>();
            _mockLogger = new Mock<ILogger<AuthController>>();
            _mockUserRepository = new Mock<IUserRepository>();
            _mockPasswordService = new Mock<IPasswordService>();
            _mockConfiguration = new Mock<IConfiguration>();

            _authController = new AuthController(
                _mockAuthenticationService.Object,
                _mockUserService.Object,
                _mockLogger.Object,
                _mockUserRepository.Object,
                _mockPasswordService.Object,
                _mockConfiguration.Object
            );
        }

        [Fact]
        public async Task GetPasswordStatus_WithValidUser_ShouldReturnPasswordStatus()
        {
            // Arrange
            var userId = "1";
            var user = new User
            {
                Id = userId,
                PasswordLastChangedAt = System.DateTime.UtcNow.AddDays(-30)
            };

            var claims = new ClaimsPrincipal(new ClaimsIdentity(new Claim[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId)
            }));

            _authController.ControllerContext = new ControllerContext()
            {
                HttpContext = new DefaultHttpContext() { User = claims }
            };

            _mockUserRepository.Setup(r => r.GetByIdAsync(userId))
                .ReturnsAsync(user);

            _mockConfiguration.Setup(c => c.GetValue<int>("Authentication:PasswordExpirationDays", It.IsAny<int>()))
                .Returns(90);

            _mockConfiguration.Setup(c => c.GetValue<int>("Authentication:PasswordExpirationWarningDays", It.IsAny<int>()))
                .Returns(7);

            // Act
            var result = await _authController.GetPasswordStatus();

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var statusResponse = Assert.IsType<PasswordStatusResponse>(okResult.Value);
            
            Assert.NotNull(statusResponse.PasswordLastChanged);
            Assert.Equal(60, statusResponse.DaysUntilExpiration); // 90 - 30
            Assert.False(statusResponse.IsExpired);
            Assert.False(statusResponse.NeedsChange);
            Assert.False(statusResponse.Warning); // 60 days > 7 days warning period
        }

        [Fact]
        public async Task GetPasswordStatus_WithExpiredPassword_ShouldReturnExpiredStatus()
        {
            // Arrange
            var userId = "1";
            var user = new User
            {
                Id = userId,
                PasswordLastChangedAt = System.DateTime.UtcNow.AddDays(-100) // Expired
            };

            var claims = new ClaimsPrincipal(new ClaimsIdentity(new Claim[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId)
            }));

            _authController.ControllerContext = new ControllerContext()
            {
                HttpContext = new DefaultHttpContext() { User = claims }
            };

            _mockUserRepository.Setup(r => r.GetByIdAsync(userId))
                .ReturnsAsync(user);

            _mockConfiguration.Setup(c => c.GetValue<int>("Authentication:PasswordExpirationDays", It.IsAny<int>()))
                .Returns(90);

            _mockConfiguration.Setup(c => c.GetValue<int>("Authentication:PasswordExpirationWarningDays", It.IsAny<int>()))
                .Returns(7);

            // Act
            var result = await _authController.GetPasswordStatus();

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var statusResponse = Assert.IsType<PasswordStatusResponse>(okResult.Value);
            
            Assert.True(statusResponse.IsExpired);
            Assert.True(statusResponse.NeedsChange);
        }

        [Fact]
        public async Task GetPasswordStatus_WithForcedPasswordChange_ShouldReturnNeedsChange()
        {
            // Arrange
            var userId = "1";
            var user = new User
            {
                Id = userId,
                PasswordLastChangedAt = System.DateTime.UtcNow.AddDays(-30),
                ForcePasswordChange = true
            };

            var claims = new ClaimsPrincipal(new ClaimsIdentity(new Claim[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId)
            }));

            _authController.ControllerContext = new ControllerContext()
            {
                HttpContext = new DefaultHttpContext() { User = claims }
            };

            _mockUserRepository.Setup(r => r.GetByIdAsync(userId))
                .ReturnsAsync(user);

            _mockConfiguration.Setup(c => c.GetValue<int>("Authentication:PasswordExpirationDays", It.IsAny<int>()))
                .Returns(90);

            _mockConfiguration.Setup(c => c.GetValue<int>("Authentication:PasswordExpirationWarningDays", It.IsAny<int>()))
                .Returns(7);

            // Act
            var result = await _authController.GetPasswordStatus();

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var statusResponse = Assert.IsType<PasswordStatusResponse>(okResult.Value);
            
            Assert.True(statusResponse.NeedsChange);
        }
    }
}