using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chikado.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UpdateWishlistDefaultTitles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE wishlists AS w
                SET title = 'ویش لیست'
                FROM users AS u
                WHERE w.owner_id = u.id
                  AND w.visibility = 'Followers'
                  AND (
                      btrim(w.title) = ''
                      OR btrim(w.title) = 'ویش لیست من'
                      OR btrim(w.title) = 'ویش لیست ' || u.name
                      OR btrim(w.title) = 'ویش‌لیست ' || u.name
                      OR btrim(w.title) = 'ویش لیست ' || u.username
                      OR btrim(w.title) = 'ویش‌لیست ' || u.username
                  );

                UPDATE wishlists
                SET title = 'ویش لیست کلوز فرند'
                WHERE visibility = 'CloseFriends'
                  AND (btrim(title) = '' OR btrim(title) = 'دوستان نزدیک');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Legacy per-user titles are resolved dynamically; no rollback needed.
        }
    }
}
