# Security Middleware Logging Fix

## Problem
The application was experiencing duplicated logging entries with the format:
```
[User: anonymous] [User: anonymous] Access: GET /api/Auth/users/me from 127.0.0.1 (Mozilla/5.0 ...)
```

Instead of the expected format:
```
[User: user-sm-daf] Access: GET /api/Auth/users/me from 127.0.0.1 (Mozilla/5.0 ...)
```

## Root Cause
The issue was caused by two factors:

1. **Incorrect Middleware Order**: The SecurityMiddleware was registered before the authentication middleware in the pipeline, which meant it was trying to extract user information before authentication had been processed.

2. **Timing of Logging**: The SecurityMiddleware was logging access information before the request was processed by subsequent middleware, including authentication middleware.

## Solution
The fix involved two key changes:

### 1. Reordered Middleware Registration
Moved the authentication and authorization middleware registration before the SecurityMiddleware in Program.cs:

```csharp
// Authentication and authorization must come before security middleware
app.UseAuthentication();
app.UseAuthorization();

// Add security middleware after authentication
app.UseMiddleware<sigao.api.Middleware.SecurityMiddleware>();
```

### 2. Modified SecurityMiddleware Processing
Changed the SecurityMiddleware to capture access log information before processing the request but only log it after the request has been processed by subsequent middleware:

```csharp
public async Task InvokeAsync(HttpContext context)
{
    try
    {
        // Skip security checks for health checks and static files
        if (ShouldSkipSecurityCheck(context.Request.Path))
        {
            await _next(context);
            return;
        }

        // Rate limiting
        if (_options.EnableRateLimiting && !await CheckRateLimitAsync(context))
        {
            await HandleRateLimitExceededAsync(context);
            return;
        }

        // Input validation and sanitization
        if (_options.EnableInputValidation && !ValidateInput(context))
        {
            await HandleMaliciousInputAsync(context);
            return;
        }

        // Add security headers
        AddSecurityHeaders(context);

        // Store the access log information to be logged after authentication
        var accessLogInfo = CaptureAccessLogInfo(context);

        await _next(context);

        // IP-based access logging after authentication has been processed
        if (_options.EnableAccessLogging)
        {
            LogAccess(accessLogInfo, context);
        }
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error in security middleware");
        await HandleSecurityErrorAsync(context, ex);
    }
}
```

## Result
With these changes, the logs now correctly show:
- Proper user identification (e.g., `[User: user-sm-daf]`) instead of `[User: anonymous]`
- No duplicated log entries
- Accurate logging of authenticated user information

## Testing
To verify the fix:
1. Start the application
2. Authenticate with a valid user
3. Make API requests
4. Check the logs to ensure:
   - User IDs are properly extracted and displayed
   - No duplicated `[User: ...]` prefixes appear
   - Log format matches the expected pattern

This fix ensures that the SecurityMiddleware has access to properly authenticated user information when logging access requests.