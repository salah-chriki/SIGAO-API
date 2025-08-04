# Authentication System Design Document

## Overview

The authentication system will provide secure JWT-based authentication and role-based authorization for the SIGAO API. The design integrates seamlessly with the existing architecture, extending the current User model and following established patterns for services, repositories, and controllers. The system will support administrator-managed user accounts, secure password handling, and comprehensive session management.

## Architecture

### High-Level Architecture

The authentication system follows the existing layered architecture:

```
Controllers (API Layer)
    ↓
Services (Business Logic Layer)
    ↓
Repositories (Data Access Layer)
    ↓
Models/Entities (Domain Layer)
```

### Authentication Flow

```mermaid
sequenceDiagram
    participant Client
    participant AuthController
    participant AuthService
    participant UserService
    participant Database
    participant JwtService

    Client->>AuthController: POST /auth/login
    AuthController->>AuthService: ValidateCredentials(email, password)
    AuthService->>UserService: GetByEmailAsync(email)
    UserService->>Database: Query User
    Database-->>UserService: User Entity
    UserService-->>AuthService: UserDto
    AuthService->>AuthService: VerifyPassword(password, hashedPassword)
    AuthService->>JwtService: GenerateToken(user)
    JwtService-->>AuthService: JWT Token
    AuthService-->>AuthController: AuthResult
    AuthController-->>Client: JWT Token + User Info
```

## Components and Interfaces

### 1. Authentication Models

#### AuthenticationRequest
```csharp
public class AuthenticationRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
```

#### AuthenticationResponse
```csharp
public class AuthenticationResponse
{
    public string Token { get; set; } = string.Empty;
    public UserDto User { get; set; } = null!;
    public DateTime ExpiresAt { get; set; }
}
```

#### ChangePasswordRequest
```csharp
public class ChangePasswordRequest
{
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}
```

#### CreateUserRequest
```csharp
public class CreateUserRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string? DivisionId { get; set; }
}
```

### 2. Enhanced User Model

The existing User model will be extended with authentication-related properties:

```csharp
public class User : BaseEntity
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty; // New property
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string? DivisionId { get; set; }
    public Division? Division { get; set; }
    public DateTime? LastLoginAt { get; set; } // New property
    public int FailedLoginAttempts { get; set; } // New property
    public DateTime? LockedUntil { get; set; } // New property
}
```

### 3. Service Interfaces

#### IAuthenticationService
```csharp
public interface IAuthenticationService
{
    Task<AuthenticationResponse> AuthenticateAsync(AuthenticationRequest request);
    Task<bool> ValidateTokenAsync(string token);
    Task LogoutAsync(string userId);
    Task<bool> ChangePasswordAsync(string userId, ChangePasswordRequest request);
    Task<string> CreateUserAsync(CreateUserRequest request);
    Task<bool> ResetPasswordAsync(string userId, string newPassword);
}
```

#### IJwtService
```csharp
public interface IJwtService
{
    string GenerateToken(UserDto user);
    ClaimsPrincipal? ValidateToken(string token);
    bool IsTokenExpired(string token);
}
```

#### IPasswordService
```csharp
public interface IPasswordService
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string hashedPassword);
    bool ValidatePasswordComplexity(string password);
    string GenerateSecurePassword();
}
```

### 4. Authentication Controller

```csharp
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    // POST /api/auth/login
    // POST /api/auth/logout
    // POST /api/auth/change-password
    // POST /api/auth/create-user (Admin only)
    // POST /api/auth/reset-password (Admin only)
}
```

### 5. JWT Authentication Middleware

Custom middleware to handle JWT token validation and user context population:

```csharp
public class JwtAuthenticationMiddleware
{
    // Validates JWT tokens
    // Populates HttpContext.User
    // Handles token expiration
    // Logs authentication attempts
}
```

### 6. Authorization Attributes

```csharp
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class RequireRoleAttribute : Attribute
{
    public string[] Roles { get; }
    public RequireRoleAttribute(params string[] roles) => Roles = roles;
}
```

## Data Models

### Database Schema Changes

The User table will be extended with new columns:

```sql
ALTER TABLE Users ADD COLUMN PasswordHash NVARCHAR(255) NOT NULL DEFAULT '';
ALTER TABLE Users ADD COLUMN LastLoginAt DATETIME2 NULL;
ALTER TABLE Users ADD COLUMN FailedLoginAttempts INT NOT NULL DEFAULT 0;
ALTER TABLE Users ADD COLUMN LockedUntil DATETIME2 NULL;
```

### JWT Token Structure

```json
{
  "sub": "user-id",
  "email": "user@example.com",
  "role": "Admin",
  "division": "division-id",
  "iat": 1234567890,
  "exp": 1234567890,
  "iss": "sigao-api",
  "aud": "sigao-client"
}
```

## Error Handling

### Authentication Errors

- **401 Unauthorized**: Invalid credentials, expired token, inactive user
- **403 Forbidden**: Insufficient permissions for role-based access
- **429 Too Many Requests**: Rate limiting for failed login attempts
- **400 Bad Request**: Invalid input data, weak passwords

### Error Response Format

```json
{
  "error": {
    "code": "INVALID_CREDENTIALS",
    "message": "Invalid email or password",
    "details": null
  }
}
```

### Security Considerations

1. **Password Security**: Use bcrypt with appropriate work factor (12+)
2. **Rate Limiting**: Implement exponential backoff for failed attempts
3. **Account Lockout**: Temporary lockout after multiple failed attempts
4. **Token Security**: Short-lived tokens (15-30 minutes) with secure signing
5. **Audit Logging**: Log all authentication events for security monitoring
6. **Input Validation**: Comprehensive validation for all authentication inputs

## Testing Strategy

### Unit Tests

1. **Password Service Tests**
   - Password hashing and verification
   - Password complexity validation
   - Secure password generation

2. **JWT Service Tests**
   - Token generation with correct claims
   - Token validation and expiration
   - Invalid token handling

3. **Authentication Service Tests**
   - Successful authentication flow
   - Invalid credential handling
   - Account lockout logic
   - Password change validation

### Integration Tests

1. **Authentication Controller Tests**
   - Login endpoint with valid/invalid credentials
   - Password change endpoint
   - User creation endpoint (admin only)
   - Rate limiting behavior

2. **Middleware Tests**
   - JWT token validation in requests
   - User context population
   - Protected endpoint access control

### Security Tests

1. **Penetration Testing**
   - Brute force attack resistance
   - Token manipulation attempts
   - SQL injection in authentication

2. **Performance Tests**
   - Authentication endpoint load testing
   - Token validation performance
   - Database query optimization

## Configuration

### JWT Configuration (appsettings.json)

```json
{
  "Jwt": {
    "SecretKey": "your-256-bit-secret-key-here",
    "Issuer": "sigao-api",
    "Audience": "sigao-client",
    "ExpirationMinutes": 30
  },
  "Authentication": {
    "MaxFailedAttempts": 5,
    "LockoutDurationMinutes": 15,
    "PasswordComplexity": {
      "MinLength": 8,
      "RequireUppercase": true,
      "RequireLowercase": true,
      "RequireDigit": true,
      "RequireSpecialChar": true
    }
  }
}
```

### Service Registration

```csharp
// In Program.cs
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options => {
        // JWT configuration
    });

builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IPasswordService, PasswordService>();
```

## Integration Points

### Existing Controllers Protection

All existing controllers will be protected using the `[Authorize]` attribute:

```csharp
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ProjectsController : ControllerBase
{
    // Existing methods remain unchanged
}
```

### Role-Based Access Control

Specific endpoints can require certain roles:

```csharp
[Authorize(Roles = "Admin")]
[HttpPost]
public async Task<IActionResult> CreateUser(CreateUserRequest request)
{
    // Only admins can create users
}
```

### Current User Context

Controllers can access the current authenticated user:

```csharp
public class ProjectsController : ControllerBase
{
    [HttpGet("my-projects")]
    public async Task<IActionResult> GetMyProjects()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        // Use userId to filter projects
    }
}
```

This design ensures seamless integration with the existing codebase while providing comprehensive authentication and authorization capabilities.