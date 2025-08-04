using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using sigao.api.DTOs;
using sigao.api.Services;
using Xunit;

namespace sigao.api.tests
{
    public class JwtServiceTests
    {
        private readonly Mock<ILogger<JwtService>> _mockLogger;
        private readonly IConfiguration _configuration;
        private readonly JwtService _jwtService;
        private readonly UserDto _testUser;

        public JwtServiceTests()
        {
            _mockLogger = new Mock<ILogger<JwtService>>();
            
            // Create test configuration
            var configurationBuilder = new ConfigurationBuilder();
            configurationBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:SecretKey"] = "this-is-a-very-secure-256-bit-secret-key-for-testing-purposes-only",
                ["Jwt:Issuer"] = "test-issuer",
                ["Jwt:Audience"] = "test-audience",
                ["Jwt:ExpirationMinutes"] = "30"
            });
            _configuration = configurationBuilder.Build();
            
            _jwtService = new JwtService(_configuration, _mockLogger.Object);
            
            // Create test user
            _testUser = new UserDto
            {
                Id = "test-user-id",
                Email = "test@example.com",
                FullName = "Test User",
                Role = "Admin",
                IsActive = true,
                DivisionId = "test-division-id",
                DirectionId = "test-direction-id"
            };
        }

        [Fact]
        public void Constructor_WithValidConfiguration_ShouldInitializeSuccessfully()
        {
            // Arrange & Act
            var service = new JwtService(_configuration, _mockLogger.Object);
            
            // Assert
            Assert.NotNull(service);
        }

        [Fact]
        public void Constructor_WithMissingSecretKey_ShouldThrowException()
        {
            // Arrange
            var configBuilder = new ConfigurationBuilder();
            configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "test-issuer",
                ["Jwt:Audience"] = "test-audience"
            });
            var config = configBuilder.Build();
            
            // Act & Assert
            Assert.Throws<InvalidOperationException>(() => new JwtService(config, _mockLogger.Object));
        }

        [Fact]
        public void Constructor_WithShortSecretKey_ShouldThrowException()
        {
            // Arrange
            var configBuilder = new ConfigurationBuilder();
            configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:SecretKey"] = "short-key", // Less than 32 characters
                ["Jwt:Issuer"] = "test-issuer",
                ["Jwt:Audience"] = "test-audience"
            });
            var config = configBuilder.Build();
            
            // Act & Assert
            Assert.Throws<InvalidOperationException>(() => new JwtService(config, _mockLogger.Object));
        }

        [Fact]
        public void GenerateToken_WithValidUser_ShouldReturnValidToken()
        {
            // Act
            var token = _jwtService.GenerateToken(_testUser);
            
            // Assert
            Assert.NotNull(token);
            Assert.NotEmpty(token);
            
            // Verify token can be read
            var tokenHandler = new JwtSecurityTokenHandler();
            Assert.True(tokenHandler.CanReadToken(token));
            
            var jwtToken = tokenHandler.ReadJwtToken(token);
            Assert.Equal("test-issuer", jwtToken.Issuer);
            Assert.Contains("test-audience", jwtToken.Audiences);
        }

        [Fact]
        public void GenerateToken_WithValidUser_ShouldIncludeCorrectClaims()
        {
            // Act
            var token = _jwtService.GenerateToken(_testUser);
            
            // Assert
            var tokenHandler = new JwtSecurityTokenHandler();
            var jwtToken = tokenHandler.ReadJwtToken(token);
            
            var claims = jwtToken.Claims.ToList();
            
            Assert.Contains(claims, c => c.Type == ClaimTypes.NameIdentifier && c.Value == _testUser.Id);
            Assert.Contains(claims, c => c.Type == ClaimTypes.Email && c.Value == _testUser.Email);
            Assert.Contains(claims, c => c.Type == ClaimTypes.Name && c.Value == _testUser.FullName);
            Assert.Contains(claims, c => c.Type == ClaimTypes.Role && c.Value == _testUser.Role);
            Assert.Contains(claims, c => c.Type == "IsActive" && c.Value == _testUser.IsActive.ToString());
            Assert.Contains(claims, c => c.Type == "DivisionId" && c.Value == _testUser.DivisionId);
            Assert.Contains(claims, c => c.Type == "DirectionId" && c.Value == _testUser.DirectionId);
        }

        [Fact]
        public void GenerateToken_WithUserWithoutDivision_ShouldNotIncludeDivisionClaim()
        {
            // Arrange
            var userWithoutDivision = new UserDto
            {
                Id = "test-user-id",
                Email = "test@example.com",
                FullName = "Test User",
                Role = "Admin",
                IsActive = true,
                DivisionId = null,
                DirectionId = null
            };
            
            // Act
            var token = _jwtService.GenerateToken(userWithoutDivision);
            
            // Assert
            var tokenHandler = new JwtSecurityTokenHandler();
            var jwtToken = tokenHandler.ReadJwtToken(token);
            
            var claims = jwtToken.Claims.ToList();
            
            Assert.DoesNotContain(claims, c => c.Type == "DivisionId");
            Assert.DoesNotContain(claims, c => c.Type == "DirectionId");
        }

        [Fact]
        public void GenerateToken_WithValidUser_ShouldSetCorrectExpiration()
        {
            // Act
            var token = _jwtService.GenerateToken(_testUser);
            
            // Assert
            var tokenHandler = new JwtSecurityTokenHandler();
            var jwtToken = tokenHandler.ReadJwtToken(token);
            
            var expectedExpiration = DateTime.UtcNow.AddMinutes(30);
            var actualExpiration = jwtToken.ValidTo;
            
            // Allow for a small time difference (1 minute) due to execution time
            Assert.True(Math.Abs((expectedExpiration - actualExpiration).TotalMinutes) < 1);
        }

        [Fact]
        public void ValidateToken_WithValidToken_ShouldReturnClaimsPrincipal()
        {
            // Arrange
            var token = _jwtService.GenerateToken(_testUser);
            
            // Act
            var principal = _jwtService.ValidateToken(token);
            
            // Assert
            Assert.NotNull(principal);
            Assert.Equal(_testUser.Id, principal.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            Assert.Equal(_testUser.Email, principal.FindFirst(ClaimTypes.Email)?.Value);
            Assert.Equal(_testUser.Role, principal.FindFirst(ClaimTypes.Role)?.Value);
        }

        [Fact]
        public void ValidateToken_WithInvalidToken_ShouldReturnNull()
        {
            // Arrange
            var invalidToken = "invalid.token.here";
            
            // Act
            var principal = _jwtService.ValidateToken(invalidToken);
            
            // Assert
            Assert.Null(principal);
        }

        [Fact]
        public void ValidateToken_WithExpiredToken_ShouldReturnNull()
        {
            // Arrange - Create configuration with very short expiration
            var configBuilder = new ConfigurationBuilder();
            configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:SecretKey"] = "this-is-a-very-secure-256-bit-secret-key-for-testing-purposes-only",
                ["Jwt:Issuer"] = "test-issuer",
                ["Jwt:Audience"] = "test-audience",
                ["Jwt:ExpirationMinutes"] = "0" // Immediate expiration
            });
            var shortExpirationConfig = configBuilder.Build();
            var shortExpirationService = new JwtService(shortExpirationConfig, _mockLogger.Object);
            
            var token = shortExpirationService.GenerateToken(_testUser);
            
            // Wait a moment to ensure expiration
            Thread.Sleep(1000);
            
            // Act
            var principal = _jwtService.ValidateToken(token);
            
            // Assert
            Assert.Null(principal);
        }

        [Fact]
        public void ValidateToken_WithTamperedToken_ShouldReturnNull()
        {
            // Arrange
            var validToken = _jwtService.GenerateToken(_testUser);
            var tamperedToken = validToken.Substring(0, validToken.Length - 5) + "XXXXX";
            
            // Act
            var principal = _jwtService.ValidateToken(tamperedToken);
            
            // Assert
            Assert.Null(principal);
        }

        [Fact]
        public void IsTokenExpired_WithValidToken_ShouldReturnFalse()
        {
            // Arrange
            var token = _jwtService.GenerateToken(_testUser);
            
            // Act
            var isExpired = _jwtService.IsTokenExpired(token);
            
            // Assert
            Assert.False(isExpired);
        }

        [Fact]
        public void IsTokenExpired_WithExpiredToken_ShouldReturnTrue()
        {
            // Arrange - Create configuration with very short expiration
            var configBuilder = new ConfigurationBuilder();
            configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:SecretKey"] = "this-is-a-very-secure-256-bit-secret-key-for-testing-purposes-only",
                ["Jwt:Issuer"] = "test-issuer",
                ["Jwt:Audience"] = "test-audience",
                ["Jwt:ExpirationMinutes"] = "0" // Immediate expiration
            });
            var shortExpirationConfig = configBuilder.Build();
            var shortExpirationService = new JwtService(shortExpirationConfig, _mockLogger.Object);
            
            var token = shortExpirationService.GenerateToken(_testUser);
            
            // Wait a moment to ensure expiration
            Thread.Sleep(1000);
            
            // Act
            var isExpired = _jwtService.IsTokenExpired(token);
            
            // Assert
            Assert.True(isExpired);
        }

        [Fact]
        public void IsTokenExpired_WithInvalidToken_ShouldReturnTrue()
        {
            // Arrange
            var invalidToken = "invalid.token.here";
            
            // Act
            var isExpired = _jwtService.IsTokenExpired(invalidToken);
            
            // Assert
            Assert.True(isExpired);
        }

        [Fact]
        public void IsTokenExpired_WithMalformedToken_ShouldReturnTrue()
        {
            // Arrange
            var malformedToken = "not-a-jwt-token";
            
            // Act
            var isExpired = _jwtService.IsTokenExpired(malformedToken);
            
            // Assert
            Assert.True(isExpired);
        }

        [Fact]
        public void ValidateToken_WithWrongIssuer_ShouldReturnNull()
        {
            // Arrange - Create token with different issuer
            var configBuilder = new ConfigurationBuilder();
            configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:SecretKey"] = "this-is-a-very-secure-256-bit-secret-key-for-testing-purposes-only",
                ["Jwt:Issuer"] = "wrong-issuer",
                ["Jwt:Audience"] = "test-audience",
                ["Jwt:ExpirationMinutes"] = "30"
            });
            var wrongIssuerConfig = configBuilder.Build();
            var wrongIssuerService = new JwtService(wrongIssuerConfig, _mockLogger.Object);
            
            var token = wrongIssuerService.GenerateToken(_testUser);
            
            // Act - Validate with original service (different issuer)
            var principal = _jwtService.ValidateToken(token);
            
            // Assert
            Assert.Null(principal);
        }

        [Fact]
        public void ValidateToken_WithWrongAudience_ShouldReturnNull()
        {
            // Arrange - Create token with different audience
            var configBuilder = new ConfigurationBuilder();
            configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:SecretKey"] = "this-is-a-very-secure-256-bit-secret-key-for-testing-purposes-only",
                ["Jwt:Issuer"] = "test-issuer",
                ["Jwt:Audience"] = "wrong-audience",
                ["Jwt:ExpirationMinutes"] = "30"
            });
            var wrongAudienceConfig = configBuilder.Build();
            var wrongAudienceService = new JwtService(wrongAudienceConfig, _mockLogger.Object);
            
            var token = wrongAudienceService.GenerateToken(_testUser);
            
            // Act - Validate with original service (different audience)
            var principal = _jwtService.ValidateToken(token);
            
            // Assert
            Assert.Null(principal);
        }

        [Fact]
        public void GenerateToken_ShouldLogTokenGeneration()
        {
            // Act
            var token = _jwtService.GenerateToken(_testUser);
            
            // Assert
            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Information,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("JWT token generated for user")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Fact]
        public void ValidateToken_WithExpiredToken_ShouldLogWarning()
        {
            // Arrange - Create configuration with very short expiration
            var configBuilder = new ConfigurationBuilder();
            configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:SecretKey"] = "this-is-a-very-secure-256-bit-secret-key-for-testing-purposes-only",
                ["Jwt:Issuer"] = "test-issuer",
                ["Jwt:Audience"] = "test-audience",
                ["Jwt:ExpirationMinutes"] = "0" // Immediate expiration
            });
            var shortExpirationConfig = configBuilder.Build();
            var shortExpirationService = new JwtService(shortExpirationConfig, _mockLogger.Object);
            
            var token = shortExpirationService.GenerateToken(_testUser);
            
            // Wait a moment to ensure expiration
            Thread.Sleep(1000);
            
            // Act
            var principal = _jwtService.ValidateToken(token);
            
            // Assert
            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("JWT token has expired")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }
    }
}