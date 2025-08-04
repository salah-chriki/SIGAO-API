using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using System.Security.Claims;
using sigao.api.Controllers;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using Xunit;

namespace sigao.api.tests
{
    public class AuthControllerUnitTests
    {
        private readonly Mock<IAuthenticationService> _mockAuthService;
        private readonly Mock<IUserService> _mockUserService;
        private readonly Mock<ILogger<AuthController>> _mockLogger;
        private readonly Mock<IUserRepository> _mockUserRepository;
        private readonly Mock<IPasswordService> _mockPasswordService;
        private readonly AuthController _controller;

        public AuthControllerUnitTests()
        {
            _mockAuthService = new Mock<IAuthenticationService>();
            _mockUserService = new Mock<IUserService>();
            _mockLogger = new Mock<ILogger<AuthController>>();
            _mockUserRepository = new Mock<IUserRepository>();
            _mockPasswordService = new Mock<IPasswordService>();
            _controller = new AuthController(
                _mockAuthService.Object, 
                _mockUserService.Object, 
                _mockLogger.Object,
                _mockUserRepository.Object,
                _mockPasswordService.Object);
        }

        [Fact]
        public async Task Login_WithValidCredentials_ReturnsOkResult()
        {
            // Arrange
            var request = new AuthenticationRequest
            {
                Email = "test@example.com",
                Password = "password123"
            };

            var expectedResponse = new AuthenticationResponse
            {
                Token = "jwt-token",
                User = new UserDto
                {
                    Id = "user-id",
                    Email = "test@example.com",
                    FullName = "Test User",
                    Role = "Admin",
                    IsActive = true
                },
                ExpiresAt = DateTime.UtcNow.AddMinutes(30)
            };

            _mockAuthService.Setup(x => x.AuthenticateAsync(request))
                .ReturnsAsync(expectedResponse);

            // Act
            var result = await _controller.Login(request);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var response = Assert.IsType<AuthenticationResponse>(okResult.Value);
            Assert.Equal(expectedResponse.Token, response.Token);
            Assert.Equal(expectedResponse.User.Email, response.User.Email);
        }

        [Fact]
        public async Task Login_WithInvalidCredentials_ReturnsUnauthorized()
        {
            // Arrange
            var request = new AuthenticationRequest
            {
                Email = "test@example.com",
                Password = "wrongpassword"
            };

            _mockAuthService.Setup(x => x.AuthenticateAsync(request))
                .ThrowsAsync(new UnauthorizedAccessException("Invalid email or password"));

            // Act
            var result = await _controller.Login(request);

            // Assert
            var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result);
            var response = unauthorizedResult.Value;
            Assert.NotNull(response);
        }

        [Fact]
        public async Task ChangePassword_WithValidRequest_ReturnsOkResult()
        {
            // Arrange
            var request = new ChangePasswordRequest
            {
                CurrentPassword = "oldpassword",
                NewPassword = "newpassword123"
            };

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, "user-id")
            };
            var identity = new ClaimsIdentity(claims, "TestAuthType");
            var claimsPrincipal = new ClaimsPrincipal(identity);

            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext
                {
                    User = claimsPrincipal
                }
            };

            _mockAuthService.Setup(x => x.ChangePasswordAsync("user-id", request))
                .ReturnsAsync(true);

            // Act
            var result = await _controller.ChangePassword(request);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.NotNull(okResult.Value);
        }

        [Fact]
        public async Task CreateUser_WithValidRequestAsAdmin_ReturnsCreatedResult()
        {
            // Arrange
            var request = new CreateUserRequest
            {
                Email = "newuser@example.com",
                Password = "password123",
                FullName = "New User",
                Role = "User"
            };

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, "admin-id"),
                new Claim(ClaimTypes.Role, "Admin")
            };
            var identity = new ClaimsIdentity(claims, "TestAuthType");
            var claimsPrincipal = new ClaimsPrincipal(identity);

            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext
                {
                    User = claimsPrincipal
                }
            };

            var createdUserId = "new-user-id";
            var userDto = new UserDto
            {
                Id = createdUserId,
                Email = request.Email,
                FullName = request.FullName,
                Role = request.Role,
                IsActive = true
            };

            _mockAuthService.Setup(x => x.CreateUserAsync(request))
                .ReturnsAsync(createdUserId);
            _mockUserService.Setup(x => x.GetByIdWithDetailsAsync(createdUserId))
                .ReturnsAsync(userDto);

            // Act
            var result = await _controller.CreateUser(request);

            // Assert
            var createdResult = Assert.IsType<CreatedAtActionResult>(result);
            var response = Assert.IsType<UserDto>(createdResult.Value);
            Assert.Equal(userDto.Email, response.Email);
        }

        [Fact]
        public async Task ResetPassword_WithValidRequestAsAdmin_ReturnsOkResult()
        {
            // Arrange
            var request = new ResetPasswordRequest
            {
                UserId = "user-id",
                NewPassword = "newpassword123"
            };

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, "admin-id"),
                new Claim(ClaimTypes.Role, "Admin")
            };
            var identity = new ClaimsIdentity(claims, "TestAuthType");
            var claimsPrincipal = new ClaimsPrincipal(identity);

            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext
                {
                    User = claimsPrincipal
                }
            };

            _mockAuthService.Setup(x => x.ResetPasswordAsync(request.UserId, request.NewPassword))
                .ReturnsAsync(true);

            // Act
            var result = await _controller.ResetPassword(request);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.NotNull(okResult.Value);
        }

        [Fact]
        public async Task ValidateToken_WithValidToken_ReturnsOkResult()
        {
            // Arrange
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, "user-id"),
                new Claim(ClaimTypes.Email, "test@example.com"),
                new Claim(ClaimTypes.Role, "Admin")
            };
            var identity = new ClaimsIdentity(claims, "TestAuthType");
            var claimsPrincipal = new ClaimsPrincipal(identity);

            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext
                {
                    User = claimsPrincipal
                }
            };

            var userDto = new UserDto
            {
                Id = "user-id",
                Email = "test@example.com",
                FullName = "Test User",
                Role = "Admin",
                IsActive = true
            };

            _mockUserService.Setup(x => x.GetByIdWithDetailsAsync("user-id"))
                .ReturnsAsync(userDto);

            // Act
            var result = await _controller.ValidateToken();

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.NotNull(okResult.Value);
        }
    }
}