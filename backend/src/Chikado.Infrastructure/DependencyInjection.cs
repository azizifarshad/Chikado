using System.Net;
using Chikado.Application.Admin.Interfaces;
using Chikado.Application.Auth.Interfaces;
using Chikado.Application.Calendar.Interfaces;
using Chikado.Application.Contacts.Interfaces;
using Chikado.Application.Feedback.Interfaces;
using Chikado.Application.Notifications.Interfaces;
using Chikado.Application.Realtime;
using Chikado.Application.Storage;
using Chikado.Application.Users.Interfaces;
using Chikado.Application.Wishlists.Interfaces;
using Chikado.Infrastructure.Admin;
using Chikado.Infrastructure.Auth;
using Chikado.Infrastructure.Auth.Options;
using Chikado.Infrastructure.Calendar;
using Chikado.Infrastructure.Contacts;
using Chikado.Infrastructure.Feedbacks;
using Chikado.Infrastructure.Jobs;
using Chikado.Infrastructure.Notifications;
using Chikado.Infrastructure.Persistence;
using Chikado.Infrastructure.Realtime;
using Chikado.Infrastructure.Storage;
using Chikado.Infrastructure.Users;
using Chikado.Infrastructure.Wishlists;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Chikado.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var postgresConnection = configuration.GetConnectionString("Postgres");
        services.AddDbContext<ChikadoDbContext>(options =>
        {
            options.UseNpgsql(postgresConnection ?? "Host=localhost;Database=chikado;Username=chikado;Password=chikado")
                .UseSnakeCaseNamingConvention();
        });

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<SmsOptions>(configuration.GetSection(SmsOptions.SectionName));
        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.SectionName));
        services.Configure<WebPushOptions>(configuration.GetSection(WebPushOptions.SectionName));

        var redisConnection = configuration.GetConnectionString("Redis");
        services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var options = ConfigurationOptions.Parse(string.IsNullOrWhiteSpace(redisConnection) ? "localhost:6379" : redisConnection);
            options.AbortOnConnectFail = false;
            return ConnectionMultiplexer.Connect(options);
        });

        services.AddScoped<IOtpService, RedisOtpService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IFileStorageService, LocalDiskFileStorageService>();
        services.AddSingleton<SseRealtimeNotifier>();
        services.AddSingleton<IRealtimeNotifier>(sp => sp.GetRequiredService<SseRealtimeNotifier>());
        services.AddScoped<IUserProfileService, UserProfileService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<IWishlistService, WishlistService>();
        services.AddHttpClient(WishlistLinkPreviewService.HttpClientName, client =>
        {
            client.Timeout = TimeSpan.FromSeconds(15);
        }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
        {
            AllowAutoRedirect = false,
            AutomaticDecompression = DecompressionMethods.All
        });
        services.AddScoped<IWishlistLinkPreviewService, WishlistLinkPreviewService>();
        services.AddScoped<ICalendarService, CalendarService>();
        services.AddHttpClient<ICalendarOccasionSyncService, CalendarOccasionSyncService>(client =>
        {
            client.BaseAddress = new Uri("https://pnldev.com/");
            client.Timeout = TimeSpan.FromSeconds(8);
        });
        services.AddScoped<CalendarOccasionSyncJob>();
        services.AddScoped<IContactService, ContactService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IFeedbackService, FeedbackService>();
        services.AddHttpClient<WebPushService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(10);
        });
        services.AddScoped<IWebPushService, WebPushService>();
        services.AddScoped<BirthdayReminderJob>();
        services.AddScoped<ReservationFollowUpJob>();

        var smsProvider = configuration.GetValue<string>($"{SmsOptions.SectionName}:Provider");
        if (string.Equals(smsProvider, "Melipayamak", StringComparison.OrdinalIgnoreCase))
        {
            services.AddHttpClient<ISmsSender, MelipayamakSmsSender>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(12);
            });
        }
        else
        {
            services.AddScoped<ISmsSender, MockSmsSender>();
        }

        return services;
    }
}
