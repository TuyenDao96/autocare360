using GarageManagement.Application.Interfaces;
using GarageManagement.Infrastructure.Jobs;
using GarageManagement.Infrastructure.Persistence;
using GarageManagement.Infrastructure.Services;
using GarageManagement.API.Middleware;
using Hangfire;
using Hangfire.Redis.StackExchange;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.IdentityModel.Tokens;
using Minio;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Garage Management API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme.",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();

// Database
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddScoped<ITenantContext, TenantContext>();

builder.Services.AddDbContext<AppDbContext>((sp, options) =>
{
    options.UseNpgsql(connectionString);
});

// Infrastructure services
builder.Services.AddScoped<IPasswordHasher, PasswordHasher>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IMinioService, MinioService>();
builder.Services.AddSingleton<IOtpService>(sp =>
{
    var cache = sp.GetRequiredService<IMemoryCache>();
    var isDev = builder.Environment.IsDevelopment();
    return new OtpService(cache, isDev);
});

// Data Protection (for encrypting Zalo tokens)
builder.Services.AddDataProtection()
    .SetApplicationName("GarageManagement");

// Register application services
builder.Services.AddHttpClient();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IZaloOaService, ZaloOaService>();
builder.Services.AddScoped<IPdfService, PdfService>();
builder.Services.AddScoped<ISubscriptionService, SubscriptionService>();

// MinIO client
var minioEndpoint = builder.Configuration["MinIO:Endpoint"] ?? "localhost:9000";
var minioAccessKey = builder.Configuration["MinIO:AccessKey"] ?? "minioadmin";
var minioSecretKey = builder.Configuration["MinIO:SecretKey"] ?? "minioadmin";
var minioUseSsl = bool.Parse(builder.Configuration["MinIO:UseSsl"] ?? "false");

builder.Services.AddSingleton<IMinioClient>(sp =>
    new MinioClient()
        .WithEndpoint(minioEndpoint)
        .WithCredentials(minioAccessKey, minioSecretKey)
        .WithSSL(minioUseSsl)
        .Build()
);

// JWT Authentication
var jwtSecret = builder.Configuration["Jwt:Secret"]
    ?? throw new InvalidOperationException("JWT Secret not configured.");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

// CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        var origins = builder.Configuration["AllowedOrigins"]?.Split(',')
            ?? new[] { "http://localhost:3000" };
        policy.WithOrigins(origins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// Hangfire with Redis
var redisConnection = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
builder.Services.AddHangfire(config =>
{
    config.SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
          .UseSimpleAssemblyNameTypeSerializer()
          .UseRecommendedSerializerSettings()
          .UseRedisStorage(redisConnection, new RedisStorageOptions
          {
              Prefix = "hangfire:",
              InvisibilityTimeout = TimeSpan.FromMinutes(30)
          });
});

// Run Hangfire server in API process (also used by worker container)
var isWorker = builder.Configuration.GetValue<bool>("DOTNET_RUNNING_AS_WORKER", false)
    || Environment.GetEnvironmentVariable("DOTNET_RUNNING_AS_WORKER") == "true";

builder.Services.AddHangfireServer(options =>
{
    options.WorkerCount = isWorker ? 10 : 2;
    options.Queues = isWorker
        ? new[] { "maintenance", "debt", "usage", "zalo", "default" }
        : new[] { "default" };
});

// Health checks
builder.Services.AddHealthChecks()
    .AddNpgSql(connectionString, name: "database")
    .AddCheck<MinioHealthCheck>("minio");

var app = builder.Build();

// Auto-migrate on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    await SeedData.SeedAsync(scope.ServiceProvider);
    await SeedData.SeedPlatformAdminAsync(scope.ServiceProvider);

    // Register recurring Hangfire jobs
    var jobManager = scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();

    jobManager.AddOrUpdate<MaintenanceReminderJob>(
        "maintenance-reminder-daily",
        job => job.ExecuteAsync(),
        Cron.Daily(2, 0)); // 2 AM daily

    jobManager.AddOrUpdate<DebtReminderJob>(
        "debt-reminder-daily",
        job => job.ExecuteAsync(),
        Cron.Daily(3, 0)); // 3 AM daily

    jobManager.AddOrUpdate<UsageMetricsJob>(
        "usage-metrics-hourly",
        job => job.ExecuteAsync(),
        Cron.Hourly(15)); // :15 every hour

    jobManager.AddOrUpdate<MaterializedViewRefreshJob>(
        "mv-refresh-hourly",
        job => job.ExecuteAsync(),
        Cron.Hourly(30)); // :30 every hour

    jobManager.AddOrUpdate<TrialExpirationJob>(
        "trial-expiration-daily",
        job => job.ExecuteAsync(),
        Cron.Daily(1, 0)); // 1 AM daily

    jobManager.AddOrUpdate<MonthlyBillingJob>(
        "monthly-billing",
        job => job.ExecuteAsync(),
        "0 6 1 * *"); // 6 AM on 1st of month

    jobManager.AddOrUpdate<NonPaymentSuspensionJob>(
        "non-payment-suspension-daily",
        job => job.ExecuteAsync(),
        Cron.Daily(4, 0)); // 4 AM daily

    jobManager.AddOrUpdate<InstallmentOverdueJob>(
        "installment-overdue-daily",
        job => job.ExecuteAsync(),
        Cron.Daily(5, 0)); // 5 AM daily
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<TenantSuspensionMiddleware>();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<SubscriptionEnforcementMiddleware>();
app.UseMiddleware<FeatureFlagMiddleware>();

// Hangfire Dashboard (secured to PlatformAdmin/SuperAdmin)
app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = new[] { new HangfireDashboardAuthFilter() }
});

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
