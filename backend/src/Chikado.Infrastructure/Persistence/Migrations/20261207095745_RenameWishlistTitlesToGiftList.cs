using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chikado.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenameWishlistTitlesToGiftList : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE wishlists AS w
                SET title = 'لیست کادو'
                FROM users AS u
                WHERE w.owner_id = u.id
                  AND w.visibility = 'Followers'
                  AND (
                      btrim(w.title) = ''
                      OR btrim(w.title) IN ('ویش لیست', 'ویش‌لیست', 'ویش لیست من', 'ویش‌لیست من', 'لیست کادو من')
                      OR btrim(w.title) = 'ویش لیست ' || u.name
                      OR btrim(w.title) = 'ویش‌لیست ' || u.name
                      OR btrim(w.title) = 'ویش لیست ' || u.username
                      OR btrim(w.title) = 'ویش‌لیست ' || u.username
                  );

                UPDATE wishlists
                SET title = 'لیست کادو کلوز فرند'
                WHERE visibility = 'CloseFriends'
                  AND btrim(title) IN ('', 'دوستان نزدیک', 'ویش لیست کلوز فرند', 'ویش‌لیست کلوز فرند');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE wishlists
                SET title = 'ویش لیست'
                WHERE visibility = 'Followers'
                  AND btrim(title) = 'لیست کادو';

                UPDATE wishlists
                SET title = 'ویش لیست کلوز فرند'
                WHERE visibility = 'CloseFriends'
                  AND btrim(title) = 'لیست کادو کلوز فرند';
                """);
        }
    }
}
