# Authentication Workflow Diagram

## Login Process Flow

```mermaid
sequenceDiagram
    participant Client
    participant AuthController
    participant AuthService
    participant UserRepository
    participant PasswordService
    participant JwtService
    participant UserMapper
    participant Database

    Client->>AuthController: POST /api/auth/login
    Note over Client,AuthController: { email, password }
    
    AuthController->>AuthController: Validate ModelState
    alt ModelState Invalid
        AuthController-->>Client: 400 BadRequest
    end
    
    AuthController->>AuthService: AuthenticateAsync(request)
    
    AuthService->>UserRepository: GetByEmailWithDetailsAsync(email)
    Note over UserRepository: Includes Division & Direction
    UserRepository->>Database: Query with Include
    Database-->>UserRepository: User with Division/Direction
    UserRepository-->>AuthService: User entity
    
    alt User Not Found
        AuthService-->>AuthController: UnauthorizedAccessException
        AuthController-->>Client: 401 Unauthorized
    end
    
    alt User Inactive
        AuthService-->>AuthController: UnauthorizedAccessException
        AuthController-->>Client: 401 Unauthorized
    end
    
    AuthService->>AuthService: IsAccountLocked(user)
    alt Account Locked
        AuthService-->>AuthController: UnauthorizedAccessException
        AuthController-->>Client: 401 Unauthorized
    end
    
    AuthService->>PasswordService: VerifyPassword(password, hash)
    PasswordService-->>AuthService: isValid
    
    alt Password Invalid
        AuthService->>AuthService: IncrementFailedLoginAttemptsAsync(user)
        AuthService->>UserRepository: UpdateAsync(user)
        UserRepository->>Database: Update failed attempts
        AuthService-->>AuthController: UnauthorizedAccessException
        AuthController-->>Client: 401 Unauthorized
    end
    
    AuthService->>AuthService: ResetFailedLoginAttemptsAsync(user)
    AuthService->>UserRepository: UpdateAsync(user)
    UserRepository->>Database: Reset failed attempts
    
    AuthService->>UserRepository: UpdateAsync(user)
    Note over UserRepository: Update LastLoginAt
    UserRepository->>Database: Update last login
    
    AuthService->>UserMapper: ToDto(user)
    Note over UserMapper: Maps DirectionId from Division
    UserMapper-->>AuthService: UserDto with DirectionId
    
    AuthService->>JwtService: GenerateToken(userDto)
    JwtService-->>AuthService: JWT Token
    
    AuthService-->>AuthController: AuthenticationResponse
    Note over AuthService,AuthController: { token, user, expiresAt }
    
    AuthController-->>Client: 200 OK with token & user data
```

## Token Validation Process

```mermaid
sequenceDiagram
    participant Client
    participant AuthController
    participant UserService
    participant UserRepository
    participant Database

    Client->>AuthController: GET /api/auth/validate
    Note over Client,AuthController: Authorization: Bearer <token>
    
    AuthController->>AuthController: Extract Claims from Token
    Note over AuthController: userId, email, role
    
    alt Invalid Token Claims
        AuthController-->>Client: 400 BadRequest
    end
    
    AuthController->>UserService: GetByIdWithDetailsAsync(userId)
    UserService->>UserRepository: GetByIdWithDetailsAsync(userId)
    UserRepository->>Database: Query with Include
    Database-->>UserRepository: User with Division/Direction
    UserRepository-->>UserService: User entity
    UserService-->>AuthController: UserDto
    
    alt User Not Found
        AuthController-->>Client: 401 Unauthorized
    end
    
    AuthController-->>Client: 200 OK with user data
    Note over AuthController,Client: { valid: true, user: UserDto }
```

## Password Change Process

```mermaid
sequenceDiagram
    participant Client
    participant AuthController
    participant AuthService
    participant UserRepository
    participant PasswordService
    participant Database

    Client->>AuthController: POST /api/auth/change-password
    Note over Client,AuthController: { currentPassword, newPassword }
    
    AuthController->>AuthController: Extract userId from Token
    AuthController->>AuthService: ChangePasswordAsync(userId, request)
    
    AuthService->>UserRepository: GetByIdAsync(userId)
    UserRepository->>Database: Query User
    Database-->>UserRepository: User entity
    UserRepository-->>AuthService: User
    
    alt User Not Found
        AuthService-->>AuthController: false
        AuthController-->>Client: 400 BadRequest
    end
    
    AuthService->>PasswordService: VerifyPassword(currentPassword, hash)
    PasswordService-->>AuthService: isValid
    
    alt Current Password Invalid
        AuthService-->>AuthController: false
        AuthController-->>Client: 400 BadRequest
    end
    
    AuthService->>PasswordService: ValidatePasswordComplexity(newPassword)
    PasswordService-->>AuthService: isValid
    
    alt Password Complexity Failed
        AuthService-->>AuthController: ArgumentException
        AuthController-->>Client: 400 BadRequest
    end
    
    AuthService->>PasswordService: HashPassword(newPassword)
    PasswordService-->>AuthService: hashedPassword
    
    AuthService->>UserRepository: UpdateAsync(user)
    Note over UserRepository: Update password hash
    UserRepository->>Database: Update user
    
    AuthService-->>AuthController: true
    AuthController-->>Client: 200 OK
```

## User Creation Process (Admin Only)

```mermaid
sequenceDiagram
    participant Admin
    participant AuthController
    participant AuthService
    participant UserRepository
    participant PasswordService
    participant UserService
    participant Database

    Admin->>AuthController: POST /api/auth/create-user
    Note over Admin,AuthController: { email, password, fullName, role, divisionId }
    
    AuthController->>AuthController: Validate Admin Role
    alt Not Admin
        AuthController-->>Admin: 403 Forbidden
    end
    
    AuthController->>AuthService: CreateUserAsync(request)
    
    AuthService->>UserRepository: GetByEmailAsync(email)
    UserRepository->>Database: Query User
    Database-->>UserRepository: Existing User or null
    UserRepository-->>AuthService: User or null
    
    alt Email Already Exists
        AuthService-->>AuthController: InvalidOperationException
        AuthController-->>Admin: 409 Conflict
    end
    
    AuthService->>PasswordService: ValidatePasswordComplexity(password)
    PasswordService-->>AuthService: isValid
    
    alt Password Complexity Failed
        AuthService-->>AuthController: ArgumentException
        AuthController-->>Admin: 400 BadRequest
    end
    
    AuthService->>PasswordService: HashPassword(password)
    PasswordService-->>AuthService: hashedPassword
    
    AuthService->>UserRepository: AddAsync(newUser)
    UserRepository->>Database: Insert User
    Database-->>UserRepository: Created User
    UserRepository-->>AuthService: User with ID
    
    AuthService-->>AuthController: userId
    
    AuthController->>UserService: GetByIdWithDetailsAsync(userId)
    UserService-->>AuthController: UserDto with DirectionId
    
    AuthController-->>Admin: 201 Created with UserDto
```

## Account Lockout Logic

```mermaid
flowchart TD
    A[Login Attempt] --> B{User Found?}
    B -->|No| C[Return Unauthorized]
    B -->|Yes| D{User Active?}
    D -->|No| C
    D -->|Yes| E{Account Locked?}
    E -->|Yes| F{Lockout Expired?}
    F -->|No| C
    F -->|Yes| G[Reset Lockout]
    E -->|No| G
    G --> H{Password Valid?}
    H -->|No| I[Increment Failed Attempts]
    I --> J{Max Attempts Reached?}
    J -->|Yes| K[Lock Account]
    J -->|No| L[Update Failed Count]
    K --> L
    L --> C
    H -->|Yes| M[Reset Failed Attempts]
    M --> N[Update Last Login]
    N --> O[Generate JWT Token]
    O --> P[Return Success]

    style A fill:#e1f5fe
    style C fill:#ffebee
    style P fill:#e8f5e8
    style K fill:#fff3e0
```

## Data Flow for DirectionId Population

```mermaid
flowchart LR
    A[User Login] --> B[GetByEmailWithDetailsAsync]
    B --> C[Include Division]
    C --> D[Include Direction]
    D --> E[User Entity with Navigation Properties]
    E --> F[UserMapper.ToDto]
    F --> G{Division Exists?}
    G -->|Yes| H[Set DirectionId from Division.DirectionId]
    G -->|No| I[DirectionId remains null]
    H --> J[UserDto with DirectionId]
    I --> J
    J --> K[JWT Token Generation]
    K --> L[Authentication Response]

    style A fill:#e1f5fe
    style H fill:#e8f5e8
    style I fill:#fff3e0
    style L fill:#f3e5f5
```

## Security Features

### Rate Limiting & Account Lockout
- **Max Failed Attempts**: 5 (configurable)
- **Lockout Duration**: 15 minutes (configurable)
- **Failed attempts reset** on successful login
- **Automatic lockout expiration** check

### Password Security
- **Password complexity validation**
- **BCrypt hashing** for password storage
- **Password verification** using secure comparison

### JWT Token Security
- **Configurable expiration** (default 30 minutes)
- **Signed tokens** with secret key
- **Claims-based authorization**
- **Token validation** on protected endpoints

## Configuration

The authentication system uses the following configuration values:

```json
{
  "Authentication": {
    "MaxFailedAttempts": 5,
    "LockoutDurationMinutes": 15
  },
  "Jwt": {
    "ExpirationMinutes": 30,
    "SecretKey": "your-secret-key",
    "Issuer": "sigao-api",
    "Audience": "sigao-client"
  }
}
```