using Chikado.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chikado.Infrastructure.Persistence.Configurations;

public sealed class WishlistItemConfiguration : IEntityTypeConfiguration<WishlistItem>
{
    public void Configure(EntityTypeBuilder<WishlistItem> builder)
    {
        builder.ToTable("wishlist_items");
        builder.HasKey(wi => wi.Id);

        builder.Property(wi => wi.Title).HasMaxLength(200).IsRequired();
        builder.Property(wi => wi.Price).HasPrecision(18, 0);
        builder.Property(wi => wi.Brand).HasMaxLength(120);
        builder.Property(wi => wi.ImageUrl).HasMaxLength(500);
        builder.Property(wi => wi.Size).HasMaxLength(64);
        builder.Property(wi => wi.ShopUrl).HasMaxLength(1000);

        builder.HasOne(wi => wi.Wishlist)
            .WithMany(w => w.Items)
            .HasForeignKey(wi => wi.WishlistId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(wi => wi.WishlistId);
    }
}
