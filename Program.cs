using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using sigao.api.Data;
using sigao.api.Data.SeedData;
using sigao.api.Extensions;
using sigao.api.Interfaces;
using sigao.api.Services;

var builder = WebApplication.CreateBuilder(args);

// Check for command-line arguments
if (args.Contains("--generate-seed-sql"))
{
    using var loggerFactory = LoggerFactory.Create(b => b.AddConsole());
    var logger = loggerFactory.CreateLogger<Program>();
    
    await SeedScriptGenerator.GenerateSqlScriptAsync(logger);
    Console.WriteLine("SQL seed script generated successfully at: Data/SeedData/seed_data.sql");
    return;
}

// Configure Serilog for ASP.NET Core
builder.Host.UseSerilog(
    (context, configuration) => configuration.ReadFrom.Configuration(context.Configuration)
);

// Add services to the container.
builder
    .Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System
            .Text
            .Json
            .Serialization
            .ReferenceHandler
            .IgnoreCycles;
        options.JsonSerializerOptions.WriteIndented = true;
        options.JsonSerializerOptions.PropertyNamingPolicy = System
            .Text
            .Json
            .JsonNamingPolicy
            .CamelCase;
        // Add enum string converter to serialize enums as strings instead of numbers
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    });

// Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlServerOptions =>
            sqlServerOptions.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)
    )
);

// Configure Authentication Options
builder.Services.Configure<sigao.api.Services.AuthenticationOptions>(
    builder.Configuration.GetSection("Authentication")
);

// Document Management Services
builder.Services.AddDocumentManagement(builder.Configuration);

// Authentication & Authorization
var jwtSettings = builder.Configuration.GetSection("Jwt");
var secretKey =
    jwtSettings["SecretKey"]
    ?? throw new InvalidOperationException("JWT SecretKey is not configured");
// The key in appsettings.json is public (it is in the repository): anyone holding it can mint an Admin token.
// Outside Development and the test host, the real key must come from the environment (Jwt__SecretKey) (audit SEC-02).
if (!builder.Environment.IsDevelopment() && !builder.Environment.IsEnvironment("Testing")
    && (secretKey == "your-256-bit-secret-key-here-change-in-production-environment-for-security" || secretKey.Length < 32))
    throw new InvalidOperationException("Jwt:SecretKey is the committed placeholder or shorter than 32 characters; set Jwt__SecretKey for this environment.");

builder
    .Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings["Issuer"],
            ValidAudience = jwtSettings["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
            ClockSkew = TimeSpan.Zero,
        };

        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                context
                    .HttpContext.RequestServices.GetRequiredService<ILogger<Program>>()
                    .LogWarning("JWT Authentication failed: {Error}", context.Exception.Message);
                return Task.CompletedTask;
            },
            OnTokenValidated = async context =>
            {
                // A token outlives a deactivation or deletion by up to Jwt:ExpirationHours: check the account is
                // still active on every request (one primary-key lookup) (audit SEC-11)
                var userId = context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                if (userId == null || !await db.Users.AsNoTracking().AnyAsync(u => u.Id == userId && u.IsActive))
                {
                    context.Fail("The account is inactive or no longer exists");
                    return;
                }
                context
                    .HttpContext.RequestServices.GetRequiredService<ILogger<Program>>()
                    .LogDebug("JWT Token validated for user: {UserId}", userId);
            },
        };
    });

builder.Services.AddAuthorization();

// Brute force and mail-bombing guard on the anonymous auth endpoints (audit hardening). One window per client IP:
// behind the Next.js proxy the IP comes from X-Forwarded-For, trusted from loopback only (see UseForwardedHeaders).
var authRequestsPerMinute = builder.Configuration.GetValue("Security:AuthRateLimitPerMinute", 10);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = authRequestsPerMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

// Browsers reach the API through the Next.js rewrite (same origin) and server actions call it server to server,
// so CORS only has to admit the configured front end(s), not every origin.
var corsOrigins = builder.Configuration.GetSection("Security:AllowedCorsOrigins").Get<string[]>()
    ?.Append(builder.Configuration["Frontend:BaseUrl"] ?? "").Where(o => !string.IsNullOrWhiteSpace(o)).Select(o => o.TrimEnd('/')).Distinct().ToArray()
    ?? new[] { (builder.Configuration["Frontend:BaseUrl"] ?? "http://localhost:3000").TrimEnd('/') };

// Application Services
builder.Services.AddHttpContextAccessor();
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices();
builder.Services.AddAuthenticationServices();

// SignalR for real-time progress tracking
builder.Services.AddSignalR();

// Configure document cache options
builder.Services.Configure<sigao.api.Models.DocumentCacheOptions>(
    builder.Configuration.GetSection("DocumentCache"));

// Configure security options
builder.Services.Configure<sigao.api.Models.SecurityOptions>(
    builder.Configuration.GetSection("Security"));

// Add memory caching
builder.Services.AddMemoryCache();

// Email Service
builder.Services.AddScoped<IEmailService, EmailService>();

// Background services - maintenance features removed
// builder.Services.AddHostedService<sigao.api.Services.DocumentBackgroundService>();

// API Documentation
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "My API", Version = "v1" });

    c.AddSecurityDefinition(
        "Bearer",
        new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.ApiKey,
            Scheme = "Bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description =
                "Enter 'Bearer' [space] and then your token in the text input below.\n\nExample: \"Bearer eyJhbGciOi...\"",
        }
    );

    c.AddSecurityRequirement(
        new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer",
                    },
                },
                Array.Empty<string>()
            },
        }
    );
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// Uploaded documents are not served as static files: that bypassed authentication and every permission check.
// They are read through GET /api/documents/{id}/download, which applies both (audit SEC-03).

app.UseForwardedHeaders(new ForwardedHeadersOptions { ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor });
app.UseCors(policy => policy.WithOrigins(corsOrigins).AllowAnyMethod().AllowAnyHeader());
app.UseRateLimiter();

// Authentication and authorization must come before security middleware
app.UseAuthentication();
app.UseAuthorization();

// Add security middleware after authentication
// app.UseMiddleware<sigao.api.Middleware.SecurityMiddleware>();

// Add document API exception handling middleware
app.UseMiddleware<sigao.api.Middleware.DocumentApiExceptionMiddleware>();

app.MapControllers();

// Map SignalR hubs
app.MapHub<SIGAO_API_2.Hubs.DocumentProgressHub>("/hubs/document-progress");

// Simple startup log
app.Logger.LogInformation("SIGAO API starting in {Environment}", app.Environment.EnvironmentName);

app.MapGet("/", () => "Hello from SIGQO test API");

try
{
    app.Run();
}
catch (Exception ex)
{
    app.Logger.LogCritical(ex, "Application terminated unexpectedly");
    throw;
}

public partial class Program { }