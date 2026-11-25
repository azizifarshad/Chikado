using Chikado.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chikado.Infrastructure.Persistence.Configurations;

public sealed class WishlistFavoriteConfiguration : IEntityTypeConfiguration<WishlistFavorite>
{
    public void Configure(EntityTypeBuilder<WishlistFavorite> builder)
    {
        builder.ToTable("wishlist_favorites");
        builder.HasKey(wf => new { wf.UserId, wf.WishlistItemId });

        builder.HasOne(wf => wf.User)
            .WithMany()
            .HasForeignKey(wf => wf.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(wf => wf.WishlistItem)
            .WithMany(wi => wi.Favorites)
            .HasForeignKey(wf => wf.WishlistItemId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
