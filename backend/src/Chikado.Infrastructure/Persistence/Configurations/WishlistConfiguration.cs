using Chikado.Domain.Entities;
using Chikado.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chikado.Infrastructure.Persistence.Configurations;

public sealed class WishlistConfiguration : IEntityTypeConfiguration<Wishlist>
{
    public void Configure(EntityTypeBuilder<Wishlist> builder)
    {
        builder.ToTable("wishlists");
        builder.HasKey(w => w.Id);

        builder.Property(w => w.Title).HasMaxLength(200).IsRequired();
        builder.Property(w => w.Visibility)
            .HasConversion<string>()
            .HasMaxLength(24)
            .IsRequired()
            .HasDefaultValue(WishlistVisibility.Followers);
        builder.Property(w => w.IsPublic)
            .IsRequired()
            .HasDefaultValue(false);

        builder.HasOne(w => w.Owner)
            .WithMany(u => u.Wishlists)
            .HasForeignKey(w => w.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(w => new { w.OwnerId, w.Visibility }).IsUnique();
    }
}
