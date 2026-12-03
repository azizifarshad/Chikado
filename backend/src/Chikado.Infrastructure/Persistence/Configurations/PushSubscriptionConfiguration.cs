using Chikado.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chikado.Infrastructure.Persistence.Configurations;

public sealed class PushSubscriptionConfiguration : IEntityTypeConfiguration<PushSubscription>
{
    public void Configure(EntityTypeBuilder<PushSubscription> builder)
    {
        builder.ToTable("push_subscriptions");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Endpoint).HasMaxLength(2048).IsRequired();
        builder.Property(p => p.P256dh).HasMaxLength(512).IsRequired();
        builder.Property(p => p.Auth).HasMaxLength(512).IsRequired();
        builder.Property(p => p.UserAgent).HasMaxLength(512);

        builder.HasOne(p => p.User)
            .WithMany()
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(p => p.Endpoint).IsUnique();
        builder.HasIndex(p => p.UserId);
    }
}
