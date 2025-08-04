# Implementation Plan

- [x] 1. Set up authentication infrastructure and dependencies

  - Add required NuGet packages for JWT authentication and password hashing
  - Configure JWT authentication in Program.cs with bearer token validation
  - Add authentication configuration section to appsettings.json
  - _Requirements: 2.1, 3.1, 5.1_

- [x] 2. Extend User model for authentication

  - Add PasswordHash, LastLoginAt, FailedLoginAttempts, and LockedUntil properties to User model
  - Create Entity Framework migration for new User table columns
  - Update AppDbContext to handle new User properties
  - _Requirements: 6.1, 6.2, 2.5_

- [x] 3. Create authentication DTOs and request models

  - Implement AuthenticationRequest class for login credentials
  - Implement AuthenticationResponse class with token and user information
  - Implement ChangePasswordRequest class for password updates
  - Implement CreateUserRequest class for admin user creation
  - _Requirements: 2.1, 2.4, 7.1, 1.1_

- [x] 4. Implement password service for secure password handling

  - Create IPasswordService interface with hashing and validation methods
  - Implement PasswordService class using bcrypt for password hashing
  - Add password complexity validation with configurable requirements
  - Write unit tests for password hashing, verification, and validation
  - _Requirements: 6.1, 6.2, 6.3, 1.4, 7.2_

- [x] 5. Implement JWT service for token management

  - Create IJwtService interface with token generation and validation methods
  - Implement JwtService class for creating and validating JWT tokens
  - Configure JWT token claims with user ID, email, role, and division
  - Write unit tests for token generation, validation, and expiration handling
  - _Requirements: 3.1, 3.2, 3.4, 2.1, 2.4_

- [x] 6. Register authentication services in dependency injection

  - Add PasswordService and JwtService registration to ServiceCollectionExtensions
  - Configure authentication options binding in Program.cs
  - Add authentication service registrations for upcoming services
  - _Requirements: 5.1, 5.5_

- [x] 7. Create authentication service with business logic

  - Create IAuthenticationService interface with authentication methods
  - Implement AuthenticationService class with login, logout, and password change logic
  - Add rate limiting and account lockout logic for failed login attempts
  - Implement user creation method for administrators
  - Write unit tests for authentication flows and security features

  - _Requirements: 2.1, 2.2, 2.3, 2.5, 7.1, 7.2, 7.4, 1.1, 8.1, 8.4_

- [x] 8. Create authentication controller endpoints

  - Implement AuthController class with login, logout, and password change endpoints
  - Add admin-only endpoints for user creation and password reset
  - Implement proper error handling and HTTP status codes
  - Add input validation and model binding for all endpoints
  - Write integration tests for all authentication endpoints
  - _Requirements: 2.1, 2.2, 7.1, 7.3, 1.1, 8.1, 8.4_

- [x] 9. Create role-based authorization attributes

  - Implement RequireRoleAttribute for method-level role authorization
  - Add role validation logic that checks user claims against required roles

  - Implement proper forbidden responses for insufficient permissions
  - Write unit tests for role-based access control

  - _Requirements: 4.1, 4.2, 4.3, 4.4_

- [x] 10. Update existing controllers with authentication

  - Add [Authorize] attributes to all existing controllers
  - Add role-specific authorization to admin-only endpoints
  - Update UsersController to use authentication for user management
  - Ensure existing API functionality remains unchanged
  - _Requirements: 5.1, 4.1, 8.1, 8.2, 8.3_

- [x] 11. Write unit tests for password service


  - Create unit tests for password hashing and verification
  - Test password complexity validation with various scenarios
  - Test secure password generation functionality
  - Add tests for edge cases and error handling
  - _Requirements: 6.1, 6.2, 6.3, 1.4, 7.2_

- [x] 12. Create comprehensive integration tests
  - Write integration tests for complete authentication flows
  - Test protected endpoint access with valid and invalid tokens
  - Test role-based authorization across different user roles
  - Test rate limiting and account lockout functionality
  - Verify existing API functionality works with authentication enabled
  - _Requirements: 2.1, 2.2, 2.5, 4.1, 4.2, 5.1, 5.2_
