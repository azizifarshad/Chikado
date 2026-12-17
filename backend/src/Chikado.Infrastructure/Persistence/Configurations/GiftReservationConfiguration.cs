using Chikado.Domain.Entities;
using Chikado.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chikado.Infrastructure.Persistence.Configurations;

public sealed class GiftReservationConfiguration : IEntityTypeConfiguration<GiftReservation>
{
    public void Configure(EntityTypeBuilder<GiftReservation> builder)
    {
        builder.ToTable("gift_reservations");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.HasOne(r => r.WishlistItem)
            .WithMany(wi => wi.Reservations)
            .HasForeignKey(r => r.WishlistItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.Owner)
            .WithMany()
            .HasForeignKey(r => r.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.Reserver)
            .WithMany()
            .HasForeignKey(r => r.ReserverId)
            .OnDelete(DeleteBehavior.Cascade);

        // Enforce single active reservation per wishlist item (no group gifting)
        builder.HasIndex(r => r.WishlistItemId)
            .IsUnique()
            .HasFilter($"status = '{nameof(ReservationStatus.Active)}'");

        // Enforce single active reservation per reserver per profile owner
        builder.HasIndex(r => new { r.OwnerId, r.ReserverId })
            .IsUnique()
            .HasFilter($"status = '{nameof(ReservationStatus.Active)}'");

        builder.HasIndex(r => new { r.Status, r.TargetDate });
        builder.HasIndex(r => r.ReserverId);
    }
}
