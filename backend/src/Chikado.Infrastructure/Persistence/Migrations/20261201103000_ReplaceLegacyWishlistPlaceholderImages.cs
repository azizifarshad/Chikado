using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chikado.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceLegacyWishlistPlaceholderImages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE wishlist_items
                SET image_url = '/images/wishlist-placeholder.webp'
                WHERE image_url IS NULL
                   OR btrim(image_url) = ''
                   OR lower(btrim(image_url)) IN (
                       '/images/wishlist-1.jpg',
                       '/images/wishlist-2.jpg',
                       '/images/wishlist-3.jpg',
                       '/images/wishlist-4.jpg'
                   );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Legacy placeholder images were deleted from public/images; no rollback needed.
        }
    }
}
