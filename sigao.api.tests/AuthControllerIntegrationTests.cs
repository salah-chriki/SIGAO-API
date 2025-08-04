using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using sigao.api.Data;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using Xunit;
using sigao.api.Mappers;

namespace sigao.api.tests
{
    public class AuthControllerIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;
        private readonly HttpClient _client;
        private readonly JsonSerializerOptions _jsonOptions;

        public AuthControllerIntegrationTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    // Remove the existing DbContext registration
                    var descriptor = services.SingleOrDefault(
                        d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                    if (descriptor != null)
                        services.Remove(descriptor);

                    // Add InMemory database for testing
                    services.AddDbContext<AppDbContext>(options =>
                    {
                        options.UseInMemoryDatabase("TestDb_" + Guid.NewGuid().ToString());
                    });
                });
            });

            _client = _factory.CreateClient();
            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };
        }

        #region Helper Methods

        private async Task<string> CreateTestUserAndGetTokenAsync(string email = "admin@test.com", string role = "Admin")
        {
            using var scope = _factory.Services.CreateScope();
            var authService = scope.ServiceProvider.GetRequiredService<IAuthenticationService>();
            
            var createUserRequest = new CreateUserRequest
            {
                Email = email,
                Password = "TestPassword123!",
                FullName = "Test Admin",
                Role = role,
                DivisionId = "test-division-id"
            };

            await authService.CreateUserAsync(createUserRequest);

            var loginRequest = new AuthenticationRequest
            {
                Email = email,
                Password = "TestPassword123!"
            };

            var authResponse = await authService.AuthenticateAsync(loginRequest);
            return authResponse.Token;
        }

        private StringContent CreateJsonContent(object obj)
        {
            var json = JsonSerializer.Serialize(obj, _jsonOptions);
            return new StringContent(json, Encoding.UTF8, "application/json");
        }

        private async Task<T?> DeserializeResponseAsync<T>(HttpResponseMessage response)
        {
            var content = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<T>(content, _jsonOptions);
        }

        #endregion

        #region Login Tests

        [Fact]
        public async Task Login_WithValidCredentials_ShouldReturnOkWithToken()
        {
            // Arrange
            var token = await CreateTestUserAndGetTokenAsync();
            var request = new AuthenticationRequest
            {
                Email = "admin@test.com",
                Password = "TestPassword123!"
            };

            // Act
            var response = await _client.PostAsync("/api/auth/login", CreateJsonContent(request));

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            
            var authResponse = await DeserializeResponseAsync<AuthenticationResponse>(response);
            Assert.NotNull(authResponse);
            Assert.NotEmpty(authResponse.Token);
            Assert.Equal("admin@test.com", authResponse.User.Email);
            Assert.Equal("Admin", authResponse.User.Role);
            Assert.True(authResponse.ExpiresAt > DateTime.UtcNow);
        }

        [Fact]
        public async Task Login_WithInvalidCredentials_ShouldReturnUnauthorized()
        {
            // Arrange
            var request = new AuthenticationRequest
            {
                Email = "nonexistent@test.com",
                Password = "WrongPassword123!"
            };

            // Act
            var response = await _client.PostAsync("/api/auth/login", CreateJsonContent(request));

            // Assert
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            
            var content = await response.Content.ReadAsStringAsync();
            Assert.Contains("Invalid email or password", content);
        }

        [Fact]
        public async Task Login_WithInvalidModelState_ShouldReturnBadRequest()
        {
            // Arrange
            var request = new AuthenticationRequest
            {
                Email = "invalid-email",
                Password = ""
            };

            // Act
            var response = await _client.PostAsync("/api/auth/login", CreateJsonContent(request));

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Login_WithInactiveUser_ShouldReturnUnauthorized()
        {
            // Arrange
            using var scope = _factory.Services.CreateScope();
            var authService = scope.ServiceProvider.GetRequiredService<IAuthenticationService>();
            var userService = scope.ServiceProvider.GetRequiredService<IUserService>();
            
            // Create user
            var createUserRequest = new CreateUserRequest
            {
                Email = "inactive@test.com",
                Password = "TestPassword123!",
                FullName = "Inactive User",
                Role = "User"
            };
            var userId = await authService.CreateUserAsync(createUserRequest);

            // Deactivate user
            var user = await userService.GetByIdAsync(userId);
            user.IsActive = false;
            var userDto=UserMapper.ToModel(user);
            await userService.UpdateAsync(userId, userDto);

            var request = new AuthenticationRequest
            {
                Email = "inactive@test.com",
                Password = "TestPassword123!"
            };

            // Act
            var response = await _client.PostAsync("/api/auth/login", CreateJsonContent(request));

            // Assert
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            
            var content = await response.Content.ReadAsStringAsync();
            Assert.Contains("User account is inactive", content);
        }

        #endregion

        #region Logout Tests

        [Fact]
        public async Task Logout_WithValidToken_ShouldReturnOk()
        {
            // Arrange
            var token = await CreateTestUserAndGetTokenAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await _client.PostAsync("/api/auth/logout", null);

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            
            var content = await response.Content.ReadAsStringAsync();
            Assert.Contains("Logged out successfully", content);
        }

        [Fact]
        public async Task Logout_WithoutToken_ShouldReturnUnauthorized()
        {
            // Act
            var response = await _client.PostAsync("/api/auth/logout", null);

            // Assert
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task Logout_WithInvalidToken_ShouldReturnUnauthorized()
        {
            // Arrange
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "invalid-token");

            // Act
            var response = await _client.PostAsync("/api/auth/logout", null);

            // Assert
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        #endregion

        #region Change Password Tests

        [Fact]
        public async Task ChangePassword_WithValidRequest_ShouldReturnOk()
        {
            // Arrange
            var token = await CreateTestUserAndGetTokenAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var request = new ChangePasswordRequest
            {
                CurrentPassword = "TestPassword123!",
                NewPassword = "NewPassword123!"
            };

            // Act
            var response = await _client.PostAsync("/api/auth/change-password", CreateJsonContent(request));

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            
            var content = await response.Content.ReadAsStringAsync();
            Assert.Contains("Password changed successfully", content);
        }

        [Fact]
        public async Task ChangePassword_WithoutToken_ShouldReturnUnauthorized()
        {
            // Arrange
            var request = new ChangePasswordRequest
            {
                CurrentPassword = "TestPassword123!",
                NewPassword = "NewPassword123!"
            };

            // Act
            var response = await _client.PostAsync("/api/auth/change-password", CreateJsonContent(request));

            // Assert
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task ChangePassword_WithInvalidCurrentPassword_ShouldReturnBadRequest()
        {
            // Arrange
            var token = await CreateTestUserAndGetTokenAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var request = new ChangePasswordRequest
            {
                CurrentPassword = "WrongPassword123!",
                NewPassword = "NewPassword123!"
            };

            // Act
            var response = await _client.PostAsync("/api/auth/change-password", CreateJsonContent(request));

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            
            var content = await response.Content.ReadAsStringAsync();
            Assert.Contains("Current password is incorrect", content);
        }

        [Fact]
        public async Task ChangePassword_WithWeakNewPassword_ShouldReturnBadRequest()
        {
            // Arrange
            var token = await CreateTestUserAndGetTokenAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var request = new ChangePasswordRequest
            {
                CurrentPassword = "TestPassword123!",
                NewPassword = "weak"
            };

            // Act
            var response = await _client.PostAsync("/api/auth/change-password", CreateJsonContent(request));

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            
            var content = await response.Content.ReadAsStringAsync();
            Assert.Contains("complexity requirements", content);
        }

        [Fact]
        public async Task ChangePassword_WithInvalidModelState_ShouldReturnBadRequest()
        {
            // Arrange
            var token = await CreateTestUserAndGetTokenAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var request = new ChangePasswordRequest
            {
                CurrentPassword = "",
                NewPassword = ""
            };

            // Act
            var response = await _client.PostAsync("/api/auth/change-password", CreateJsonContent(request));

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        #endregion

        #region Create User Tests

        [Fact]
        public async Task CreateUser_WithValidRequestAsAdmin_ShouldReturnCreated()
        {
            // Arrange
            var token = await CreateTestUserAndGetTokenAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var request = new CreateUserRequest
            {
                Email = "newuser@test.com",
                Password = "NewUserPassword123!",
                FullName = "New User",
                Role = "User",
                DivisionId = "test-division-id"
            };

            // Act
            var response = await _client.PostAsync("/api/auth/create-user", CreateJsonContent(request));

            // Assert
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            
            var userDto = await DeserializeResponseAsync<UserDto>(response);
            Assert.NotNull(userDto);
            Assert.Equal("newuser@test.com", userDto.Email);
            Assert.Equal("New User", userDto.FullName);
            Assert.Equal("User", userDto.Role);
            Assert.True(userDto.IsActive);
        }

        [Fact]
        public async Task CreateUser_WithoutAdminRole_ShouldReturnForbidden()
        {
            // Arrange
            var token = await CreateTestUserAndGetTokenAsync("user@test.com", "User");
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var request = new CreateUserRequest
            {
                Email = "newuser@test.com",
                Password = "NewUserPassword123!",
                FullName = "New User",
                Role = "User"
            };

            // Act
            var response = await _client.PostAsync("/api/auth/create-user", CreateJsonContent(request));

            // Assert
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_WithoutToken_ShouldReturnUnauthorized()
        {
            // Arrange
            var request = new CreateUserRequest
            {
                Email = "newuser@test.com",
                Password = "NewUserPassword123!",
                FullName = "New User",
                Role = "User"
            };

            // Act
            var response = await _client.PostAsync("/api/auth/create-user", CreateJsonContent(request));

            // Assert
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task CreateUser_WithExistingEmail_ShouldReturnConflict()
        {
            // Arrange
            var token = await CreateTestUserAndGetTokenAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var request = new CreateUserRequest
            {
                Email = "admin@test.com", // Same email as the admin user
                Password = "NewUserPassword123!",
                FullName = "Duplicate User",
                Role = "User"
            };

            // Act
            var response = await _client.PostAsync("/api/auth/create-user", CreateJsonContent(request));

            // Assert
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            
            var content = await response.Content.ReadAsStringAsync();
            Assert.Contains("already exists", content);
        }

        [Fact]
        public async Task CreateUser_WithInvalidModelState_ShouldReturnBadRequest()
        {
            // Arrange
            var token = await CreateTestUserAndGetTokenAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var request = new CreateUserRequest
            {
                Email = "invalid-email",
                Password = "weak",
                FullName = "",
                Role = ""
            };

            // Act
            var response = await _client.PostAsync("/api/auth/create-user", CreateJsonContent(request));

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        #endregion

        #region Reset Password Tests

        [Fact]
        public async Task ResetPassword_WithValidRequestAsAdmin_ShouldReturnOk()
        {
            // Arrange
            var adminToken = await CreateTestUserAndGetTokenAsync();
            
            // Create a regular user
            using var scope = _factory.Services.CreateScope();
            var authService = scope.ServiceProvider.GetRequiredService<IAuthenticationService>();
            var createUserRequest = new CreateUserRequest
            {
                Email = "user@test.com",
                Password = "UserPassword123!",
                FullName = "Regular User",
                Role = "User"
            };
            var userId = await authService.CreateUserAsync(createUserRequest);

            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

            var request = new ResetPasswordRequest
            {
                UserId = userId,
                NewPassword = "ResetPassword123!"
            };

            // Act
            var response = await _client.PostAsync("/api/auth/reset-password", CreateJsonContent(request));

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            
            var content = await response.Content.ReadAsStringAsync();
            Assert.Contains("Password reset successfully", content);
        }

        [Fact]
        public async Task ResetPassword_WithoutAdminRole_ShouldReturnForbidden()
        {
            // Arrange
            var userToken = await CreateTestUserAndGetTokenAsync("user@test.com", "User");
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", userToken);

            var request = new ResetPasswordRequest
            {
                UserId = "some-user-id",
                NewPassword = "ResetPassword123!"
            };

            // Act
            var response = await _client.PostAsync("/api/auth/reset-password", CreateJsonContent(request));

            // Assert
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task ResetPassword_WithoutToken_ShouldReturnUnauthorized()
        {
            // Arrange
            var request = new ResetPasswordRequest
            {
                UserId = "some-user-id",
                NewPassword = "ResetPassword123!"
            };

            // Act
            var response = await _client.PostAsync("/api/auth/reset-password", CreateJsonContent(request));

            // Assert
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task ResetPassword_WithNonExistentUser_ShouldReturnNotFound()
        {
            // Arrange
            var adminToken = await CreateTestUserAndGetTokenAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

            var request = new ResetPasswordRequest
            {
                UserId = "non-existent-user-id",
                NewPassword = "ResetPassword123!"
            };

            // Act
            var response = await _client.PostAsync("/api/auth/reset-password", CreateJsonContent(request));

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            
            var content = await response.Content.ReadAsStringAsync();
            Assert.Contains("User not found", content);
        }

        [Fact]
        public async Task ResetPassword_WithWeakPassword_ShouldReturnBadRequest()
        {
            // Arrange
            var adminToken = await CreateTestUserAndGetTokenAsync();
            
            // Create a regular user
            using var scope = _factory.Services.CreateScope();
            var authService = scope.ServiceProvider.GetRequiredService<IAuthenticationService>();
            var createUserRequest = new CreateUserRequest
            {
                Email = "user@test.com",
                Password = "UserPassword123!",
                FullName = "Regular User",
                Role = "User"
            };
            var userId = await authService.CreateUserAsync(createUserRequest);

            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

            var request = new ResetPasswordRequest
            {
                UserId = userId,
                NewPassword = "weak"
            };

            // Act
            var response = await _client.PostAsync("/api/auth/reset-password", CreateJsonContent(request));

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            
            var content = await response.Content.ReadAsStringAsync();
            Assert.Contains("complexity requirements", content);
        }

        [Fact]
        public async Task ResetPassword_WithInvalidModelState_ShouldReturnBadRequest()
        {
            // Arrange
            var adminToken = await CreateTestUserAndGetTokenAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

            var request = new ResetPasswordRequest
            {
                UserId = "",
                NewPassword = ""
            };

            // Act
            var response = await _client.PostAsync("/api/auth/reset-password", CreateJsonContent(request));

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        #endregion

        #region Token Validation Tests

        [Fact]
        public async Task ValidateToken_WithValidToken_ShouldReturnOkWithUserInfo()
        {
            // Arrange
            var token = await CreateTestUserAndGetTokenAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await _client.GetAsync("/api/auth/validate");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            
            var content = await response.Content.ReadAsStringAsync();
            Assert.Contains("\"valid\":true", content);
            Assert.Contains("admin@test.com", content);
        }

        [Fact]
        public async Task ValidateToken_WithoutToken_ShouldReturnUnauthorized()
        {
            // Act
            var response = await _client.GetAsync("/api/auth/validate");

            // Assert
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task ValidateToken_WithInvalidToken_ShouldReturnUnauthorized()
        {
            // Arrange
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "invalid-token");

            // Act
            var response = await _client.GetAsync("/api/auth/validate");

            // Assert
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        #endregion

        #region Rate Limiting Tests

        [Fact]
        public async Task Login_WithMultipleFailedAttempts_ShouldLockAccount()
        {
            // Arrange
            await CreateTestUserAndGetTokenAsync("locktest@test.com");
            
            var request = new AuthenticationRequest
            {
                Email = "locktest@test.com",
                Password = "WrongPassword123!"
            };

            // Act - Make multiple failed login attempts
            for (int i = 0; i < 5; i++)
            {
                await _client.PostAsync("/api/auth/login", CreateJsonContent(request));
            }

            // Try one more time - should be locked
            var response = await _client.PostAsync("/api/auth/login", CreateJsonContent(request));

            // Assert
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            
            var content = await response.Content.ReadAsStringAsync();
            Assert.Contains("locked", content);
        }

        #endregion

        #region End-to-End Authentication Flow Tests

        [Fact]
        public async Task AuthenticationFlow_CreateUserLoginChangePasswordLogout_ShouldWorkEndToEnd()
        {
            // Arrange
            var adminToken = await CreateTestUserAndGetTokenAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

            // Step 1: Create a new user
            var createUserRequest = new CreateUserRequest
            {
                Email = "flowtest@test.com",
                Password = "FlowTestPassword123!",
                FullName = "Flow Test User",
                Role = "User"
            };

            var createResponse = await _client.PostAsync("/api/auth/create-user", CreateJsonContent(createUserRequest));
            Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

            // Step 2: Login with the new user
            _client.DefaultRequestHeaders.Authorization = null;
            var loginRequest = new AuthenticationRequest
            {
                Email = "flowtest@test.com",
                Password = "FlowTestPassword123!"
            };

            var loginResponse = await _client.PostAsync("/api/auth/login", CreateJsonContent(loginRequest));
            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

            var authResponse = await DeserializeResponseAsync<AuthenticationResponse>(loginResponse);
            Assert.NotNull(authResponse);
            var userToken = authResponse.Token;

            // Step 3: Change password
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", userToken);
            var changePasswordRequest = new ChangePasswordRequest
            {
                CurrentPassword = "FlowTestPassword123!",
                NewPassword = "NewFlowTestPassword123!"
            };

            var changePasswordResponse = await _client.PostAsync("/api/auth/change-password", CreateJsonContent(changePasswordRequest));
            Assert.Equal(HttpStatusCode.OK, changePasswordResponse.StatusCode);

            // Step 4: Logout
            var logoutResponse = await _client.PostAsync("/api/auth/logout", null);
            Assert.Equal(HttpStatusCode.OK, logoutResponse.StatusCode);

            // Step 5: Verify new password works
            _client.DefaultRequestHeaders.Authorization = null;
            var newLoginRequest = new AuthenticationRequest
            {
                Email = "flowtest@test.com",
                Password = "NewFlowTestPassword123!"
            };

            var newLoginResponse = await _client.PostAsync("/api/auth/login", CreateJsonContent(newLoginRequest));
            Assert.Equal(HttpStatusCode.OK, newLoginResponse.StatusCode);
        }

        #endregion
    }
}