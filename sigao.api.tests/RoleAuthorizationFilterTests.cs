using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using Moq;
using sigao.api.Attributes;
using System.Security.Claims;
using Xunit;

namespace sigao.api.tests
{
    public class RoleAuthorizationFilterTests
    {
        private readonly Mock<ILogger<RoleAuthorizationFilter>> _mockLogger;

        public RoleAuthorizationFilterTests()
        {
            _mockLogger = new Mock<ILogger<RoleAuthorizationFilter>>();
        }

        private AuthorizationFilterContext CreateAuthorizationContext(ClaimsPrincipal user, string actionName = "TestAction")
        {
            var httpContext = new DefaultHttpContext
            {
                User = user,
                Connection = { RemoteIpAddress = System.Net.IPAddress.Parse("127.0.0.1") }
            };

            var actionDescriptor = new ActionDescriptor
            {
                DisplayName = actionName
            };

            var actionContext = new ActionContext(
                httpContext,
                new RouteData(),
                actionDescriptor
            );

            return new AuthorizationFilterContext(actionContext, new List<IFilterMetadata>());
        }

        private ClaimsPrincipal CreateUser(bool isAuthenticated, string? role = null, string? userId = null, string? email = null)
        {
            var claims = new List<Claim>();
            
            if (!string.IsNullOrEmpty(userId))
                claims.Add(new Claim(ClaimTypes.NameIdentifier, userId));
            
            if (!string.IsNullOrEmpty(email))
                claims.Add(new Claim(ClaimTypes.Email, email));
            
            if (!string.IsNullOrEmpty(role))
                claims.Add(new Claim(ClaimTypes.Role, role));

            var identity = new ClaimsIdentity(claims, isAuthenticated ? "test" : null);
            return new ClaimsPrincipal(identity);
        }

        [Fact]
        public void Constructor_WithValidParameters_ShouldInitializeCorrectly()
        {
            // Arrange & Act
            var filter = new RoleAuthorizationFilter(new[] { "Admin" }, _mockLogger.Object);

            // Assert
            Assert.NotNull(filter);
        }

        [Fact]
        public void Constructor_WithNullRoles_ShouldThrowArgumentNullException()
        {
            // Arrange, Act & Assert
            Assert.Throws<ArgumentNullException>(() => 
                new RoleAuthorizationFilter(null!, _mockLogger.Object));
        }

        [Fact]
        public void Constructor_WithNullLogger_ShouldThrowArgumentNullException()
        {
            // Arrange, Act & Assert
            Assert.Throws<ArgumentNullException>(() => 
                new RoleAuthorizationFilter(new[] { "Admin" }, null!));
        }

        [Fact]
        public void OnAuthorization_WithUnauthenticatedUser_ShouldReturnUnauthorizedAndLog()
        {
            // Arrange
            var filter = new RoleAuthorizationFilter(new[] { "Admin" }, _mockLogger.Object);
            var user = CreateUser(isAuthenticated: false);
            var context = CreateAuthorizationContext(user);

            // Act
            filter.OnAuthorization(context);

            // Assert
            Assert.IsType<UnauthorizedObjectResult>(context.Result);
            var result = context.Result as UnauthorizedObjectResult;
            Assert.NotNull(result);

            // Verify logging
            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Unauthorized access attempt")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Fact]
        public void OnAuthorization_WithAuthenticatedUserButNoRole_ShouldReturnForbiddenAndLog()
        {
            // Arrange
            var filter = new RoleAuthorizationFilter(new[] { "Admin" }, _mockLogger.Object);
            var user = CreateUser(isAuthenticated: true, userId: "user123", email: "test@example.com");
            var context = CreateAuthorizationContext(user);

            // Act
            filter.OnAuthorization(context);

            // Assert
            Assert.IsType<ObjectResult>(context.Result);
            var result = context.Result as ObjectResult;
            Assert.NotNull(result);
            Assert.Equal(403, result.StatusCode);

            // Verify logging
            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("has no role claim")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Fact]
        public void OnAuthorization_WithCorrectRole_ShouldAllowAccessAndLog()
        {
            // Arrange
            var filter = new RoleAuthorizationFilter(new[] { "Admin" }, _mockLogger.Object);
            var user = CreateUser(isAuthenticated: true, role: "Admin", userId: "user123", email: "admin@example.com");
            var context = CreateAuthorizationContext(user);

            // Act
            filter.OnAuthorization(context);

            // Assert
            Assert.Null(context.Result);

            // Verify debug logging
            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Debug,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("successfully authorized")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Fact]
        public void OnAuthorization_WithIncorrectRole_ShouldReturnForbiddenAndLog()
        {
            // Arrange
            var filter = new RoleAuthorizationFilter(new[] { "Admin" }, _mockLogger.Object);
            var user = CreateUser(isAuthenticated: true, role: "User", userId: "user123", email: "user@example.com");
            var context = CreateAuthorizationContext(user);

            // Act
            filter.OnAuthorization(context);

            // Assert
            Assert.IsType<ObjectResult>(context.Result);
            var result = context.Result as ObjectResult;
            Assert.NotNull(result);
            Assert.Equal(403, result.StatusCode);

            // Verify the error response structure
            var errorResponse = result.Value as dynamic;
            Assert.NotNull(errorResponse);

            // Verify logging
            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("attempted to access") && v.ToString()!.Contains("requiring roles")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Fact]
        public void OnAuthorization_WithMultipleRolesAndUserHasOne_ShouldAllowAccess()
        {
            // Arrange
            var filter = new RoleAuthorizationFilter(new[] { "Admin", "Manager", "Supervisor" }, _mockLogger.Object);
            var user = CreateUser(isAuthenticated: true, role: "Manager", userId: "user123", email: "manager@example.com");
            var context = CreateAuthorizationContext(user);

            // Act
            filter.OnAuthorization(context);

            // Assert
            Assert.Null(context.Result);
        }

        [Fact]
        public void OnAuthorization_WithCaseInsensitiveRoleMatch_ShouldAllowAccess()
        {
            // Arrange
            var filter = new RoleAuthorizationFilter(new[] { "Admin" }, _mockLogger.Object);
            var user = CreateUser(isAuthenticated: true, role: "admin", userId: "user123", email: "admin@example.com");
            var context = CreateAuthorizationContext(user);

            // Act
            filter.OnAuthorization(context);

            // Assert
            Assert.Null(context.Result);
        }

        [Fact]
        public void OnAuthorization_WithEmptyRole_ShouldReturnForbiddenAndLog()
        {
            // Arrange
            var filter = new RoleAuthorizationFilter(new[] { "Admin" }, _mockLogger.Object);
            var user = CreateUser(isAuthenticated: true, role: "", userId: "user123", email: "user@example.com");
            var context = CreateAuthorizationContext(user);

            // Act
            filter.OnAuthorization(context);

            // Assert
            Assert.IsType<ObjectResult>(context.Result);
            var result = context.Result as ObjectResult;
            Assert.NotNull(result);
            Assert.Equal(403, result.StatusCode);

            // Verify logging
            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("has no role claim")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Fact]
        public void OnAuthorization_ShouldIncludeDetailedErrorResponse()
        {
            // Arrange
            var requiredRoles = new[] { "Admin", "Manager" };
            var filter = new RoleAuthorizationFilter(requiredRoles, _mockLogger.Object);
            var user = CreateUser(isAuthenticated: true, role: "User", userId: "user123", email: "user@example.com");
            var context = CreateAuthorizationContext(user);

            // Act
            filter.OnAuthorization(context);

            // Assert
            Assert.IsType<ObjectResult>(context.Result);
            var result = context.Result as ObjectResult;
            Assert.NotNull(result);
            Assert.Equal(403, result.StatusCode);

            // Verify the error response contains detailed information
            var errorResponse = result.Value as dynamic;
            Assert.NotNull(errorResponse);
            
            // The response should contain error details
            var errorProperty = errorResponse.GetType().GetProperty("error");
            Assert.NotNull(errorProperty);
        }

        [Fact]
        public void OnAuthorization_WithNullIdentity_ShouldReturnUnauthorized()
        {
            // Arrange
            var filter = new RoleAuthorizationFilter(new[] { "Admin" }, _mockLogger.Object);
            var user = new ClaimsPrincipal(); // No identity
            var context = CreateAuthorizationContext(user);

            // Act
            filter.OnAuthorization(context);

            // Assert
            Assert.IsType<UnauthorizedObjectResult>(context.Result);
        }
    }
}