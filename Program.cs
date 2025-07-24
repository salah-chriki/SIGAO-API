using Microsoft.EntityFrameworkCore;
using sigao.api.Extensions;
using sigao.api.Data;
using Serilog;
using Serilog.Events;
using Serilog.Context;

var builder = WebApplication.CreateBuilder(args);

// Ensure logs directory exists
var logsDirectory = Path.Combine(Directory.GetCurrentDirectory(), "logs");
if (!Directory.Exists(logsDirectory))
{
    Directory.CreateDirectory(logsDirectory);
}

// Configure structured logging
Log.Logger = new LoggerConfiguration()
    // Set base logging level
    .MinimumLevel.Information()
    
    // Configure specific namespace levels
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .MinimumLevel.Override("System", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
    .MinimumLevel.Override("sigao.api", LogEventLevel.Debug)
    
    // Enrich with context
    .Enrich.FromLogContext()
    .Enrich.WithEnvironmentName()
    .Enrich.WithThreadId()
    .Enrich.WithMachineName()
    
    // Always write to console for development feedback
    .WriteTo.Console(
        outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    
    // Development vs Production configuration
    .WriteTo.File(
        Path.Combine(logsDirectory, "sigao-api-.log"),
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 7,
        fileSizeLimitBytes: 10 * 1024 * 1024, // 10MB
        buffered: false,
        flushToDiskInterval: TimeSpan.FromSeconds(1),
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
    .CreateLogger();

// Configure Serilog for ASP.NET Core
builder.Host.UseSerilog();

// Add services to the container.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.WriteIndented = true;
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });

// Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
    .EnableSensitiveDataLogging());

// Authentication & Authorization
builder.Services.AddAuthentication();
builder.Services.AddAuthorization();

// Application Services
builder.Services.AddHttpContextAccessor();
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices();

// API Documentation
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowLocal3000", policy =>
    {
        policy.WithOrigins("http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowLocal3000");

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

try
{
    Log.Information("=================================================================");
    Log.Information("SIGAO API Starting");
    Log.Information("Environment: {Environment}", app.Environment.EnvironmentName);
    Log.Information("Log Directory: {LogDirectory}", logsDirectory);
    Log.Information("Date: {Date}", DateTimeOffset.Now);
    Log.Information("=================================================================");
    
    app.Run();
    
    Log.Information("SIGAO API stopped cleanly");
}
catch (Exception ex)
{
    Log.Fatal(ex, "SIGAO API terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}
