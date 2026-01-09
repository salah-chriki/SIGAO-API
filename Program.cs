using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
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
            OnTokenValidated = context =>
            {
                context
                    .HttpContext.RequestServices.GetRequiredService<ILogger<Program>>()
                    .LogDebug(
                        "JWT Token validated for user: {UserId}",
                        context.Principal?.FindFirst("sub")?.Value
                    );
                return Task.CompletedTask;
            },
        };
    });

builder.Services.AddAuthorization();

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

// Configure static file serving for uploaded documents
var documentOptions = builder.Configuration.GetSection("DocumentManagement").Get<sigao.api.Models.DocumentManagementOptions>();
var storagePath = documentOptions?.StoragePath ?? builder.Configuration.GetSection("FileStorage")["StoragePath"];

if (!string.IsNullOrEmpty(storagePath))
{
    var uploadsPath = Path.Combine(Directory.GetCurrentDirectory(), storagePath);
    Directory.CreateDirectory(uploadsPath); // Ensure directory exists
    
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(uploadsPath),
        RequestPath = "/uploads/documents"
    });
    
    app.Logger.LogInformation("Static file serving configured for uploads at: {UploadsPath} -> /uploads/documents", uploadsPath);
}

app.UseCors(policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());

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