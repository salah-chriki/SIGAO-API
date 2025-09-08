# Security Middleware Access Logging Enhancement

## Issue Description
The access logging in the SecurityMiddleware was showing `[User: ]` instead of the actual user ID in log messages. The logging format was:

**Before:**
```
Access: GET /api/directions from 127.0.0.1 (node)
```

**Expected:**
```
[User: userID] Access: GET /api/directions from 127.0.0.1 (node)
```

## Root Cause
The `LogAccess` method in `SecurityMiddleware` was only logging the client IP address without extracting the authenticated user ID from the JWT token claims.

## Solution Implemented

### 1. Enhanced LogAccess Method
Modified the `LogAccess` method to include user identification:

```csharp
private void LogAccess(HttpContext context)
{
    var userId = GetUserIdentifier(context);
    var clientId = GetClientIdentifier(context);
    var userAgent = context.Request.Headers["User-Agent"].FirstOrDefault() ?? "Unknown";
    var method = context.Request.Method;
    var path = context.Request.Path;

    _logger.LogInformation("[User: {UserId}] Access: {Method} {Path} from {ClientId} ({UserAgent})",
        userId, method, path, clientId, userAgent);
}
```

### 2. New GetUserIdentifier Method
Added a new method to extract user ID from JWT token claims:

```csharp
private string GetUserIdentifier(HttpContext context)
{
    // Try to get the user ID from JWT claims
    if (context.User?.Identity?.IsAuthenticated == true)
    {
        var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!string.IsNullOrEmpty(userId))
        {
            return userId;
        }

        // Fallback to other common claim types
        var userIdClaim = context.User.FindFirst("sub")?.Value ?? 
                         context.User.FindFirst("userid")?.Value ?? 
                         context.User.FindFirst("id")?.Value;
        if (!string.IsNullOrEmpty(userIdClaim))
        {
            return userIdClaim;
        }

        // If we have claims but no user ID, show as authenticated but unknown
        return "authenticated-user";
    }

    // No authentication or anonymous access
    return "anonymous";
}
```

### 3. Added Required Using Statement
Added `System.Security.Claims` namespace for claim types access.

## Log Format Examples

### Authenticated User
```
[User: user-12345] Access: GET /api/directions from 127.0.0.1 (Mozilla/5.0...)
```

### Anonymous User
```
[User: anonymous] Access: GET /api/public/health from 127.0.0.1 (curl/7.68.0)
```

### Authenticated but Unknown User ID
```
[User: authenticated-user] Access: GET /api/directions from 127.0.0.1 (node)
```

## JWT Token Integration

The solution leverages the existing JWT token structure where user IDs are stored in the `ClaimTypes.NameIdentifier` claim:

```csharp
// From JwtService.GenerateToken()
var claims = new List<Claim>
{
    new(ClaimTypes.NameIdentifier, user.Id),
    new(ClaimTypes.Email, user.Email),
    new(ClaimTypes.Name, user.FullName),
    new(ClaimTypes.Role, user.Role),
    // ... other claims
};
```

## Benefits

1. **Enhanced Audit Trail**: Logs now clearly identify which user performed each action
2. **Security Monitoring**: Easier to track user-specific access patterns and potential security issues
3. **Debugging**: Simplified troubleshooting of user-specific issues
4. **Compliance**: Better audit logs for regulatory compliance requirements
5. **Backwards Compatible**: Still shows IP address and user agent information

## Testing

The fix can be tested by:

1. Making authenticated API calls and checking the log output
2. Making unauthenticated calls to verify "anonymous" logging
3. Using invalid tokens to verify "authenticated-user" fallback
4. Checking various endpoints to ensure consistent logging format

## Files Modified

- `c:\Users\Salah\Desktop\Work\SIGAO-API\Middleware\SecurityMiddleware.cs`
  - Enhanced `LogAccess` method
  - Added `GetUserIdentifier` method
  - Added `System.Security.Claims` using statement

## Related Components

- **JWT Service**: Generates tokens with proper user ID claims
- **Authentication Controllers**: Use `ClaimTypes.NameIdentifier` for user identification
- **Authorization**: Middleware runs after authentication, ensuring user claims are available

The enhancement maintains all existing functionality while providing the requested user identification in access logs.