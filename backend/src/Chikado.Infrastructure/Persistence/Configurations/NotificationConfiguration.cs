using Chikado.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chikado.Infrastructure.Persistence.Configurations;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications");
        builder.HasKey(n => n.Id);

        builder.Property(n => n.Type).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(n => n.Title).HasMaxLength(200).IsRequired();
        builder.Property(n => n.Message).HasMaxLength(1000).IsRequired();
        builder.Property(n => n.TargetUrl).HasMaxLength(500);
        builder.Property(n => n.ReminderGroupKey).HasMaxLength(160);
        builder.Property(n => n.ActionKind).HasMaxLength(64);
        builder.Property(n => n.ActionResponse).HasMaxLength(16);

        builder.HasOne(n => n.RecipientUser)
            .WithMany(u => u.Notifications)
            .HasForeignKey(n => n.RecipientUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(n => n.ActorUser)
            .WithMany()
            .HasForeignKey(n => n.ActorUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(n => n.GiftItem)
            .WithMany()
            .HasForeignKey(n => n.GiftItemId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(n => n.Reservation)
            .WithMany()
            .HasForeignKey(n => n.ReservationId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(n => new { n.RecipientUserId, n.IsRead, n.CreatedAt });
        builder.HasIndex(n => new { n.RecipientUserId, n.Type, n.ActorUserId });
    }
}
