using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Serilog;
using sigao.api.Data;
using sigao.api.Data.SeedData;
using sigao.api.Extensions;
using sigao.api.Health;
using sigao.api.Interfaces;
using sigao.api.Logging;
using sigao.api.Services;

// Startup failures (bad configuration, unreachable database at migration time…) happen before the host's logger
// exists: the bootstrap logger records them instead of letting the process die silently.
Log.Logger = LoggingSetup.CreateBootstrapLogger();

// The command switches are not configuration: left in, the command-line configuration provider reads the argument
// that follows a bare switch as its value, so `--migrate --ConnectionStrings:DefaultConnection=...` lost the
// connection string.
string[] commandSwitches = ["--migrate", "--dry-run", "--generate-seed-sql", "--create-admin"];
var configurationArgs = args.Where(a => !commandSwitches.Contains(a)).ToArray();

// Run as a Windows service (Docs/DEPLOYMENT-WINDOWS-SERVER.md): a service starts in C:\Windows\System32, so the
// content root and the working folder (relative log and storage paths) are moved to the application's own folder.
var runsAsWindowsService = Microsoft.Extensions.Hosting.WindowsServices.WindowsServiceHelpers.IsWindowsService();
if (runsAsWindowsService) Directory.SetCurrentDirectory(AppContext.BaseDirectory);
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = configurationArgs,
    ContentRootPath = runsAsWindowsService ? AppContext.BaseDirectory : null,
});
builder.Host.UseWindowsService(service => service.ServiceName = "SigaoApi");

// Server settings kept outside the release folder (connection string, JWT key, SMTP password, absolute paths), in a
// JSON file only the service account and administrators can read. It overrides appsettings.json and the environment
// variables; the command line, added again after it, still wins.
var settingsFile = Environment.GetEnvironmentVariable("SIGAO_SETTINGS_FILE");
if (!string.IsNullOrWhiteSpace(settingsFile))
{
    builder.Configuration.AddJsonFile(settingsFile, optional: false, reloadOnChange: false);
    builder.Configuration.AddCommandLine(configurationArgs);
}

// Check for command-line arguments
if (args.Contains("--generate-seed-sql"))
{
    using var loggerFactory = LoggerFactory.Create(b => b.AddConsole());
    var logger = loggerFactory.CreateLogger<Program>();

    await SeedScriptGenerator.GenerateSqlScriptAsync(logger);
    Console.WriteLine("SQL seed script generated successfully at: Data/SeedData/seed_data.sql");
    return;
}

// Serilog for ASP.NET Core: levels and sinks from the "Serilog" section, masking and enrichers in LoggingSetup
builder.Host.UseSerilog(LoggingSetup.Configure);

// Mandatory configuration, checked once and before anything is built on it: a missing connection string or signing
// key stops the start-up here, with every missing setting named, rather than failing a user's first request.
var configurationErrors = StartupConfiguration.Errors(builder.Configuration, builder.Environment);
if (configurationErrors.Count > 0)
{
    var message = "SIGAO API cannot start, the configuration is incomplete: " + string.Join(" | ", configurationErrors);
    Log.Fatal("{StartupFailure}", message);
    Log.CloseAndFlush();
    throw new InvalidOperationException(message);
}

// Kestrel: bound what one client can hold. Uploads go up to DocumentManagement:MaxFileSize per file and several
// files per request (dossier creation); 100 MB per request covers them and refuses anything larger before reading it.
builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.AddServerHeader = false;
    kestrel.Limits.MaxRequestBodySize = builder.Configuration.GetValue("Server:MaxRequestBodyBytes", 100L * 1024 * 1024);
    kestrel.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(30);
    kestrel.Limits.KeepAliveTimeout = TimeSpan.FromMinutes(2);
});
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(form =>
    form.MultipartBodyLengthLimit = builder.Configuration.GetValue("Server:MaxRequestBodyBytes", 100L * 1024 * 1024));
// In-flight requests get this long to finish when the service is stopped (deployment, restart)
builder.Services.Configure<HostOptions>(host => host.ShutdownTimeout = TimeSpan.FromSeconds(30));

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
// every document added or given a new file gets its DocumentVersion row in the same SaveChanges
builder.Services.AddScoped<sigao.api.Data.DocumentVersionInterceptor>();
builder.Services.AddDbContext<AppDbContext>((services, options) =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlServerOptions =>
            sqlServerOptions
                .UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)
                // a query that has not answered in this time fails (and is logged) instead of holding a connection
                .CommandTimeout(builder.Configuration.GetValue("Database:CommandTimeoutSeconds", 30))
    ).AddInterceptors(services.GetRequiredService<sigao.api.Data.DocumentVersionInterceptor>())
);
builder.Services.AddSigaoHealthChecks();

// Configure Authentication Options
builder.Services.Configure<sigao.api.Services.AuthenticationOptions>(
    builder.Configuration.GetSection("Authentication")
);

// Document Management Services
builder.Services.AddDocumentManagement(builder.Configuration);

// Authentication & Authorization
var jwtSettings = builder.Configuration.GetSection("Jwt");
// present and, outside Development and the test host, not the committed placeholder: StartupConfiguration.Errors (audit SEC-02)
var secretKey = jwtSettings["SecretKey"]!;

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
            // Only the algorithm JwtService signs with: no algorithm confusion, whatever the token header claims
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            RequireSignedTokens = true,
            RequireExpirationTime = true,
            ClockSkew = TimeSpan.Zero,
        };

        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                // The exception type says why (expired, bad signature, wrong audience…) without echoing the token
                context
                    .HttpContext.RequestServices.GetRequiredService<ILogger<Program>>()
                    .LogSecurityEvent(LogLevel.Warning, SecurityEvents.TokenRejected,
                        "JWT authentication failed on {RequestPath}: {FailureType}",
                        context.HttpContext.Request.Path.Value, context.Exception.GetType().Name);
                return Task.CompletedTask;
            },
            OnTokenValidated = async context =>
            {
                // A token outlives a deactivation or deletion by up to Jwt:ExpirationHours: check the account is
                // still active on every request (one primary-key lookup) (audit SEC-11). The same lookup refuses a
                // token issued before the user's sessions were ended (sign-out, password change or reset), and
                // replaces the token's role with the stored one, so a demotion takes effect at once instead of when
                // the token expires (security audit 2026-11-14).
                var userId = context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var account = userId == null ? null : await db.Users.AsNoTracking()
                    .Where(u => u.Id == userId && u.IsActive)
                    .Select(u => new { u.Role, u.SessionsValidFrom })
                    .FirstOrDefaultAsync();
                if (account == null)
                {
                    context
                        .HttpContext.RequestServices.GetRequiredService<ILogger<Program>>()
                        .LogSecurityEvent(LogLevel.Warning, SecurityEvents.TokenRejected,
                            "Valid JWT refused for user {UserId}: the account is inactive or no longer exists", userId);
                    context.Fail("The account is inactive or no longer exists");
                    return;
                }
                if (account.SessionsValidFrom is { } validFrom)
                {
                    var issuedAt = long.TryParse(context.Principal!.FindFirst(JwtService.IssuedAtMillisecondsClaim)?.Value, out var ms) ? ms : (long?)null;
                    if (issuedAt == null || issuedAt < new DateTimeOffset(DateTime.SpecifyKind(validFrom, DateTimeKind.Utc)).ToUnixTimeMilliseconds())
                    {
                        context
                            .HttpContext.RequestServices.GetRequiredService<ILogger<Program>>()
                            .LogSecurityEvent(LogLevel.Warning, SecurityEvents.TokenRejected,
                                "Valid JWT refused for user {UserId}: issued before the user's sessions were ended", userId);
                        context.Fail("The session has ended");
                        return;
                    }
                }
                if (context.Principal!.Identity is System.Security.Claims.ClaimsIdentity identity)
                {
                    foreach (var stale in identity.FindAll(System.Security.Claims.ClaimTypes.Role).ToList())
                        identity.RemoveClaim(stale);
                    identity.AddClaim(new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role, account.Role));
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
// The per-IP window trusts X-Forwarded-For, which a client reaching Next.js directly can set to anything: a ceiling on
// all anonymous auth requests together bounds what rotating fake IPs buys (password spraying across accounts; the
// lockout already bounds guessing on one account). It is generous for a few hundred users signing in, but an attacker
// can use it up and delay sign-ins for everyone: the real fix is a proxy that overwrites the header (audit report).
// 0 turns it off.
var authRequestsPerMinuteAllClients = builder.Configuration.GetValue("Security:AuthRateLimitGlobalPerMinute", 300);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = (context, _) =>
    {
        context.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>()
            .LogSecurityEvent(LogLevel.Warning, SecurityEvents.RateLimited,
                "Rate limit exceeded on {RequestPath} from {ClientIp}",
                context.HttpContext.Request.Path.Value, context.HttpContext.Connection.RemoteIpAddress?.ToString());
        return ValueTask.CompletedTask;
    };
    if (authRequestsPerMinuteAllClients > 0)
    {
        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
            httpContext.Request.Path.StartsWithSegments("/api/auth/login")
            || httpContext.Request.Path.StartsWithSegments("/api/auth/forgot-password")
            || httpContext.Request.Path.StartsWithSegments("/api/auth/reset-password-with-token")
                ? RateLimitPartition.GetFixedWindowLimiter("auth-all-clients", _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = authRequestsPerMinuteAllClients,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                })
                : RateLimitPartition.GetNoLimiter("other"));
    }
    options.AddPolicy("auth", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = authRequestsPerMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

// Browsers reach the API through the Next.js rewrite (same origin) and server actions call it server to server,
// so CORS only has to admit the configured front end(s), not every origin.
var corsOrigins = builder.Configuration.GetSection("Security:AllowedCorsOrigins").Get<string[]>()
    ?.Append(builder.Configuration["Frontend:BaseUrl"] ?? "").Where(o => !string.IsNullOrWhiteSpace(o)).Select(o => o.TrimEnd('/')).Distinct().ToArray()
    ?? [(builder.Configuration["Frontend:BaseUrl"] ?? "http://localhost:3000").TrimEnd('/')];

// Application Services
builder.Services.AddHttpContextAccessor();
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices();
builder.Services.AddAuthenticationServices();

// Add memory caching
builder.Services.AddMemoryCache();

// JSON lists reach several MB (dashboard-projects, pending-action-projects, alerts): gzip/Brotli cut them 5-10x.
// "Fastest" because Brotli's default level costs more CPU on a 5 MB body than the bytes it saves at loopback.
// Only the default MIME types (JSON, text…) are compressed: uploaded documents (PDF, Office, images) are already
// compressed formats. EnableForHttps is safe here because /api/auth (the only responses carrying a secret next to
// request-influenced text) is excluded below (BREACH).
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    // gzip first: browsers accept both with the same weight, and the first provider wins a tie. At "Fastest", .NET's
    // Brotli made these JSON lists about twice the size of gzip's (perf round 5: 72 KB vs 33 KB for the SM's
    // dashboard list), for the same CPU. Brotli still serves a client that prefers it.
    options.Providers.Add<Microsoft.AspNetCore.ResponseCompression.GzipCompressionProvider>();
    options.Providers.Add<Microsoft.AspNetCore.ResponseCompression.BrotliCompressionProvider>();
});
builder.Services.Configure<Microsoft.AspNetCore.ResponseCompression.BrotliCompressionProviderOptions>(o =>
    o.Level = System.IO.Compression.CompressionLevel.Fastest);
builder.Services.Configure<Microsoft.AspNetCore.ResponseCompression.GzipCompressionProviderOptions>(o =>
    o.Level = System.IO.Compression.CompressionLevel.Fastest);

// Email Service
builder.Services.AddScoped<IEmailService, EmailService>();
// Password-reset e-mails leave after the request has answered (equal timing for known and unknown addresses)
builder.Services.AddSingleton<PasswordResetMailer>();
builder.Services.AddSingleton<IPasswordResetMailer>(sp => sp.GetRequiredService<PasswordResetMailer>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<PasswordResetMailer>());

// API Documentation
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "SIGAO API", Version = "v1" });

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

    // Microsoft.OpenApi 2 (Swashbuckle 10): a requirement names the scheme through a reference to the document's own
    c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = [],
    });
});

var app = builder.Build();

foreach (var warning in StartupConfiguration.Warnings(app.Configuration, app.Environment))
    app.Logger.LogWarning("Configuration: {ConfigurationWarning}", warning);

// Controlled schema deployment: `sigao.api --migrate` applies the pending EF Core migrations and exits (0 = done,
// 1 = failed); `--migrate --dry-run` only lists them. The API never migrates on an ordinary start: a release that
// needs a schema change is deployed as backup, --migrate, then start (Docs/DEPLOYMENT.md).
if (args.Contains("--migrate"))
{
    Environment.ExitCode = await DatabaseMigrator.RunAsync(app.Services, dryRun: args.Contains("--dry-run"));
    Log.CloseAndFlush();
    return;
}

// First administrator of a new database: `sigao.api --create-admin --CreateAdmin:Email=... [--CreateAdmin:FullName=...]`
// creates the account with a generated password, printed once, to be changed at first sign-in.
if (args.Contains("--create-admin"))
{
    Environment.ExitCode = await AdminAccountBootstrap.RunAsync(app.Services, app.Configuration);
    Log.CloseAndFlush();
    return;
}

// Configure the HTTP request pipeline. Order matters for logging:
// 1. forwarded headers first, so the client IP logged everywhere is the real one behind the Next.js proxy;
// 2. the correlation id, so every event below carries it;
// 3. one summary event per request;
// 4. the exception handler, so an exception anywhere below (authentication included) is logged once, with
//    the correlation id, and answered as JSON.
// X-Forwarded-For / -Proto are taken from loopback (the Next.js server on the same machine) and from the proxies
// listed in Security:KnownProxies only; from anyone else they are ignored, so a client cannot choose its own IP.
var forwardedHeaders = new ForwardedHeadersOptions
{
    ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor
        | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto,
    ForwardLimit = app.Configuration.GetValue("Security:ForwardLimit", 1),
};
foreach (var proxy in app.Configuration.GetSection("Security:KnownProxies").Get<string[]>() ?? [])
{
    if (System.Net.IPAddress.TryParse(proxy, out var address)) forwardedHeaders.KnownProxies.Add(address);
    else app.Logger.LogWarning("Configuration: Security:KnownProxies entry {Proxy} is not an IP address and is ignored", proxy);
}
app.UseForwardedHeaders(forwardedHeaders);
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseSigaoRequestLogging();
app.UseMiddleware<sigao.api.Middleware.DocumentApiExceptionMiddleware>();
// Compression wraps everything below, error bodies included; never the auth endpoints (tokens, reset links: BREACH)
app.UseWhen(context => !context.Request.Path.StartsWithSegments("/api/auth"), branch => branch.UseResponseCompression());

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// Uploaded documents are not served as static files: that bypassed authentication and every permission check.
// They are read through GET /api/documents/{id}/download, which applies both (audit SEC-03).

app.UseCors(policy => policy.WithOrigins(corsOrigins).AllowAnyMethod().AllowAnyHeader()
    .WithExposedHeaders(CorrelationIdMiddleware.HeaderName));
app.UseRateLimiter();

// Authentication and authorization must come before security middleware
// Any write may change what the alert centre shows (a dossier, a document, a reading, an account): the cached alerts
// are dropped when the write starts and again just before its response starts, so the client that made the change
// never reads alerts computed before it (Services/AlertCache.cs, perf/round-4)
app.Use(async (context, next) =>
{
    var method = context.Request.Method;
    if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method)
        || context.Request.Path.StartsWithSegments("/api/auth/login"))
    {
        await next();
        return;
    }
    var alertCache = context.RequestServices.GetRequiredService<AlertCache>();
    alertCache.Invalidate();
    context.Response.OnStarting(() => { alertCache.Invalidate(); return Task.CompletedTask; });
    try { await next(); }
    finally { alertCache.Invalidate(); }
});

app.UseAuthentication();
app.UseMiddleware<UserLogContextMiddleware>();
app.UseAuthorization();

app.MapControllers();
app.MapSigaoHealthChecks();

app.Logger.LogInformation("SIGAO API {Version} starting in {Environment}",
    LoggingSetup.Version, app.Environment.EnvironmentName);

app.MapGet("/", () => Results.Json(new { service = "sigao-api", version = LoggingSetup.Version }));

try
{
    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    // HostAbortedException is how the EF tools and WebApplicationFactory stop the host on purpose
    Log.Fatal(ex, "SIGAO API terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }
