using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chikado.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenameCloseFriendsToSpecialFriends : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE wishlists
                SET title = 'لیست کادو دوستای خاص'
                WHERE visibility = 'CloseFriends'
                  AND btrim(title) IN ('', 'دوستان نزدیک', 'دوستای خاص', 'ویش لیست کلوز فرند', 'ویش‌لیست کلوز فرند', 'لیست کادو کلوز فرند');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE wishlists
                SET title = 'لیست کادو کلوز فرند'
                WHERE visibility = 'CloseFriends'
                  AND btrim(title) = 'لیست کادو دوستای خاص';
                """);
        }
    }
}
