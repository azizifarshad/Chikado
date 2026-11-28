using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chikado.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDualWishlistsAndCloseFriends : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_wishlists_owner_id",
                table: "wishlists");

            migrationBuilder.AddColumn<string>(
                name: "visibility",
                table: "wishlists",
                type: "character varying(24)",
                maxLength: 24,
                nullable: false,
                defaultValue: "Followers");

            migrationBuilder.CreateTable(
                name: "wishlist_allowed_viewers",
                columns: table => new
                {
                    wishlist_id = table.Column<Guid>(type: "uuid", nullable: false),
                    viewer_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wishlist_allowed_viewers", x => new { x.wishlist_id, x.viewer_user_id });
                    table.ForeignKey(
                        name: "fk_wishlist_allowed_viewers_users_viewer_user_id",
                        column: x => x.viewer_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_wishlist_allowed_viewers_wishlists_wishlist_id",
                        column: x => x.wishlist_id,
                        principalTable: "wishlists",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_wishlists_owner_id_visibility",
                table: "wishlists",
                columns: new[] { "owner_id", "visibility" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_wishlist_allowed_viewers_viewer_user_id",
                table: "wishlist_allowed_viewers",
                column: "viewer_user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "wishlist_allowed_viewers");

            migrationBuilder.DropIndex(
                name: "ix_wishlists_owner_id_visibility",
                table: "wishlists");

            migrationBuilder.DropColumn(
                name: "visibility",
                table: "wishlists");

            migrationBuilder.CreateIndex(
                name: "ix_wishlists_owner_id",
                table: "wishlists",
                column: "owner_id",
                unique: true);
        }
    }
}
