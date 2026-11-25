using Chikado.Domain.Entities;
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

        builder.HasOne(w => w.Owner)
            .WithOne(u => u.Wishlist)
            .HasForeignKey<Wishlist>(w => w.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(w => w.OwnerId).IsUnique();
    }
}
