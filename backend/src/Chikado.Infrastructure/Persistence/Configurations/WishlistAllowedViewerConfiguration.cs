using Chikado.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chikado.Infrastructure.Persistence.Configurations;

public sealed class WishlistAllowedViewerConfiguration : IEntityTypeConfiguration<WishlistAllowedViewer>
{
    public void Configure(EntityTypeBuilder<WishlistAllowedViewer> builder)
    {
        builder.ToTable("wishlist_allowed_viewers");
        builder.HasKey(v => new { v.WishlistId, v.ViewerUserId });

        builder.HasOne(v => v.Wishlist)
            .WithMany(w => w.AllowedViewers)
            .HasForeignKey(v => v.WishlistId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(v => v.ViewerUser)
            .WithMany()
            .HasForeignKey(v => v.ViewerUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(v => v.ViewerUserId);
    }
}
