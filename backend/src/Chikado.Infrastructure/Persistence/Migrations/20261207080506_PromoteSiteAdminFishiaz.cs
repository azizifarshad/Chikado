using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chikado.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PromoteSiteAdminFishiaz : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE users
                SET role = 'Admin',
                    updated_at = NOW()
                WHERE LOWER(username) = 'fishiaz'
                   OR phone_number = '+989199857900';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE users
                SET role = 'User',
                    updated_at = NOW()
                WHERE LOWER(username) = 'fishiaz'
                   OR phone_number = '+989199857900';
                """);
        }
    }
}
