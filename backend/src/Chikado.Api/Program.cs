using System.Text;
using System.Text.Json;
using Chikado.Api.Auth;
using Chikado.Api.Endpoints;
using Chikado.Api.Middleware;
using Chikado.Infrastructure;
using Chikado.Infrastructure.Auth.Options;
using Chikado.Infrastructure.Jobs;
using Chikado.Infrastructure.Persistence;
using Chikado.Infrastructure.Persistence.Seed;
using Chikado.Infrastructure.Storage;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) =>
{
    configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .WriteTo.Console();
});

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddInfrastructure(builder.Configuration);

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
var signingKey = string.IsNullOrWhiteSpace(jwtOptions.SigningKey)
    ? "development_only_fallback_signing_key_32chars"
    : jwtOptions.SigningKey;

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            ClockSkew = TimeSpan.FromSeconds(15)
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (string.IsNullOrEmpty(context.Token)
                    && context.Request.Cookies.TryGetValue(AuthEndpoints.AccessTokenCookieName, out var cookieToken))
                {
                    context.Token = cookieToken;
                }
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddScoped<IAuthorizationHandler, AdminRoleHandler>();
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AdminRoleRequirement.PolicyName, policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new AdminRoleRequirement()));
});

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:3000", "http://localhost:3001", "http://admin.localhost:3001"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var healthChecks = builder.Services.AddHealthChecks();

var postgresConnection = builder.Configuration.GetConnectionString("Postgres");
if (!string.IsNullOrWhiteSpace(postgresConnection))
{
    healthChecks.AddNpgSql(postgresConnection, name: "postgresql", tags: ["ready"]);

    if (!builder.Environment.IsEnvironment("Testing"))
    {
        builder.Services.AddHangfire(config =>
            config.UseSimpleAssemblyNameTypeSerializer()
                .UseRecommendedSerializerSettings()
                .UsePostgreSqlStorage(c => c.UseNpgsqlConnection(postgresConnection)));
        builder.Services.AddHangfireServer();
    }
}

var redisConnection = builder.Configuration.GetConnectionString("Redis");
if (!string.IsNullOrWhiteSpace(redisConnection))
{
    healthChecks.AddRedis(redisConnection, name: "redis", tags: ["ready"]);
}

var app = builder.Build();

app.UseExceptionHandler();
app.UseSerilogRequestLogging();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();

var storageOptions = app.Services.GetRequiredService<IOptions<StorageOptions>>().Value;
Directory.CreateDirectory(storageOptions.LocalPath);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(storageOptions.LocalPath),
    RequestPath = "/uploads"
});

app.MapAuthEndpoints();
app.MapProfileAndUsersEndpoints();
app.MapWishlistEndpoints();
app.MapCalendarContactsNotificationsEndpoints();
app.MapPushEndpoints();
app.MapRealtimeEndpoints();
app.MapAdminEndpoints();
app.MapFeedbackEndpoints();

if (!app.Environment.IsEnvironment("Testing") && !string.IsNullOrWhiteSpace(postgresConnection))
{
    await using (var scope = app.Services.CreateAsyncScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<ChikadoDbContext>();
        await dbContext.Database.MigrateAsync();
        await SystemCalendarSeeder.SeedAsync(dbContext);
        await SystemAdminSeeder.SeedAsync(dbContext);
    }

    var recurringJobs = app.Services.GetRequiredService<IRecurringJobManager>();
    recurringJobs.AddOrUpdate<BirthdayReminderJob>(
        "daily-birthday-reminders",
        job => job.ExecuteAsync(null, CancellationToken.None),
        "*/5 * * * *");
    recurringJobs.AddOrUpdate<ReservationFollowUpJob>(
        "reservation-followup-reminders",
        job => job.ExecuteAsync(null, CancellationToken.None),
        "*/5 * * * *");
    recurringJobs.AddOrUpdate<CalendarOccasionSyncJob>(
        "monthly-calendar-occasion-sync",
        job => job.ExecuteAsync(CancellationToken.None),
        Cron.Monthly);

    var backgroundJobs = app.Services.GetRequiredService<IBackgroundJobClient>();
    backgroundJobs.Enqueue<CalendarOccasionSyncJob>(job => job.ExecuteAsync(CancellationToken.None));
}

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        var payload = new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(entry => new
            {
                name = entry.Key,
                status = entry.Value.Status.ToString(),
            }),
        };
        await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
    },
    ResultStatusCodes =
    {
        [HealthStatus.Healthy] = StatusCodes.Status200OK,
        [HealthStatus.Degraded] = StatusCodes.Status200OK,
        [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable,
    },
});

app.Run();

public partial class Program;
