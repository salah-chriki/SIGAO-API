using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Moq;
using sigao.api.Attributes;
using System.Security.Claims;
using Xunit;

namespace sigao.api.tests
{
    public class RequireRoleAttributeTests
    {
        private AuthorizationFilterContext CreateAuthorizationContext(ClaimsPrincipal user)
        {
            var httpContext = new DefaultHttpContext
            {
                User = user
            };

            var actionContext = new ActionContext(
                httpContext,
                new RouteData(),
                new ActionDescriptor()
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
        public void Constructor_WithValidRoles_ShouldInitializeCorrectly()
        {
            // Arrange & Act
            var attribute = new RequireRoleAttribute("Admin", "Manager");

            // Assert
            Assert.Equal(2, attribute.RequiredRoles.Length);
            Assert.Contains("Admin", attribute.RequiredRoles);
            Assert.Contains("Manager", attribute.RequiredRoles);
        }

        [Fact]
        public void Constructor_WithNullRoles_ShouldThrowArgumentNullException()
        {
            // Arrange, Act & Assert
            Assert.Throws<ArgumentNullException>(() => new RequireRoleAttribute(null!));
        }

        [Fact]
        public void Constructor_WithEmptyRoles_ShouldThrowArgumentException()
        {
            // Arrange, Act & Assert
            Assert.Throws<ArgumentException>(() => new RequireRoleAttribute());
        }

        [Fact]
        public void OnAuthorization_WithUnauthenticatedUser_ShouldReturnUnauthorized()
        {
            // Arrange
            var attribute = new RequireRoleAttribute("Admin");
            var user = CreateUser(isAuthenticated: false);
            var context = CreateAuthorizationContext(user);

            // Act
            attribute.OnAuthorization(context);

            // Assert
            Assert.IsType<UnauthorizedObjectResult>(context.Result);
            var result = context.Result as UnauthorizedObjectResult;
            Assert.NotNull(result);
            
            var errorResponse = result.Value as dynamic;
            Assert.NotNull(errorResponse);
        }

        [Fact]
        public void OnAuthorization_WithAuthenticatedUserButNoRole_ShouldReturnForbidden()
        {
            // Arrange
            var attribute = new RequireRoleAttribute("Admin");
            var user = CreateUser(isAuthenticated: true, userId: "user123", email: "test@example.com");
            var context = CreateAuthorizationContext(user);

            // Act
            attribute.OnAuthorization(context);

            // Assert
            Assert.IsType<ForbidResult>(context.Result);
        }

        [Fact]
        public void OnAuthorization_WithCorrectRole_ShouldAllowAccess()
        {
            // Arrange
            var attribute = new RequireRoleAttribute("Admin");
            var user = CreateUser(isAuthenticated: true, role: "Admin", userId: "user123", email: "admin@example.com");
            var context = CreateAuthorizationContext(user);

            // Act
            attribute.OnAuthorization(context);

            // Assert
            Assert.Null(context.Result);
        }

        [Fact]
        public void OnAuthorization_WithIncorrectRole_ShouldReturnForbidden()
        {
            // Arrange
            var attribute = new RequireRoleAttribute("Admin");
            var user = CreateUser(isAuthenticated: true, role: "User", userId: "user123", email: "user@example.com");
            var context = CreateAuthorizationContext(user);

            // Act
            attribute.OnAuthorization(context);

            // Assert
            Assert.IsType<ObjectResult>(context.Result);
            var result = context.Result as ObjectResult;
            Assert.NotNull(result);
            Assert.Equal(403, result.StatusCode);
            
            var errorResponse = result.Value as dynamic;
            Assert.NotNull(errorResponse);
        }

        [Fact]
        public void OnAuthorization_WithMultipleRolesAndUserHasOne_ShouldAllowAccess()
        {
            // Arrange
            var attribute = new RequireRoleAttribute("Admin", "Manager", "Supervisor");
            var user = CreateUser(isAuthenticated: true, role: "Manager", userId: "user123", email: "manager@example.com");
            var context = CreateAuthorizationContext(user);

            // Act
            attribute.OnAuthorization(context);

            // Assert
            Assert.Null(context.Result);
        }

        [Fact]
        public void OnAuthorization_WithMultipleRolesAndUserHasNone_ShouldReturnForbidden()
        {
            // Arrange
            var attribute = new RequireRoleAttribute("Admin", "Manager", "Supervisor");
            var user = CreateUser(isAuthenticated: true, role: "User", userId: "user123", email: "user@example.com");
            var context = CreateAuthorizationContext(user);

            // Act
            attribute.OnAuthorization(context);

            // Assert
            Assert.IsType<ObjectResult>(context.Result);
            var result = context.Result as ObjectResult;
            Assert.NotNull(result);
            Assert.Equal(403, result.StatusCode);
        }

        [Fact]
        public void OnAuthorization_WithCaseInsensitiveRoleMatch_ShouldAllowAccess()
        {
            // Arrange
            var attribute = new RequireRoleAttribute("Admin");
            var user = CreateUser(isAuthenticated: true, role: "admin", userId: "user123", email: "admin@example.com");
            var context = CreateAuthorizationContext(user);

            // Act
            attribute.OnAuthorization(context);

            // Assert
            Assert.Null(context.Result);
        }

        [Fact]
        public void OnAuthorization_WithEmptyRole_ShouldReturnForbidden()
        {
            // Arrange
            var attribute = new RequireRoleAttribute("Admin");
            var user = CreateUser(isAuthenticated: true, role: "", userId: "user123", email: "user@example.com");
            var context = CreateAuthorizationContext(user);

            // Act
            attribute.OnAuthorization(context);

            // Assert
            Assert.IsType<ForbidResult>(context.Result);
        }

        [Fact]
        public void OnAuthorization_WithWhitespaceRole_ShouldReturnForbidden()
        {
            // Arrange
            var attribute = new RequireRoleAttribute("Admin");
            var user = CreateUser(isAuthenticated: true, role: "   ", userId: "user123", email: "user@example.com");
            var context = CreateAuthorizationContext(user);

            // Act
            attribute.OnAuthorization(context);

            // Assert
            Assert.IsType<ObjectResult>(context.Result);
            var result = context.Result as ObjectResult;
            Assert.NotNull(result);
            Assert.Equal(403, result.StatusCode);
        }
    }
}