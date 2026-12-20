using Chikado.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chikado.Infrastructure.Persistence;

public sealed class ChikadoDbContext(DbContextOptions<ChikadoDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<UserFollow> UserFollows => Set<UserFollow>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Wishlist> Wishlists => Set<Wishlist>();
    public DbSet<WishlistAllowedViewer> WishlistAllowedViewers => Set<WishlistAllowedViewer>();
    public DbSet<WishlistItem> WishlistItems => Set<WishlistItem>();
    public DbSet<GiftReservation> GiftReservations => Set<GiftReservation>();
    public DbSet<WishlistFavorite> WishlistFavorites => Set<WishlistFavorite>();
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<CalendarEvent> CalendarEvents => Set<CalendarEvent>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<PushSubscription> PushSubscriptions => Set<PushSubscription>();
    public DbSet<SentReminder> SentReminders => Set<SentReminder>();
    public DbSet<Feedback> Feedbacks => Set<Feedback>();
    public DbSet<FeedbackReply> FeedbackReplies => Set<FeedbackReply>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ChikadoDbContext).Assembly);
    }
}
