using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chikado.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFollowStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_user_follows_followee_id",
                table: "user_follows");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "responded_at",
                table: "user_follows",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "status",
                table: "user_follows",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "Pending");

            migrationBuilder.Sql("UPDATE user_follows SET status = 'Accepted', responded_at = created_at;");

            migrationBuilder.CreateIndex(
                name: "ix_user_follows_followee_id_status",
                table: "user_follows",
                columns: new[] { "followee_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_user_follows_follower_id_status",
                table: "user_follows",
                columns: new[] { "follower_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_notifications_recipient_user_id_type_actor_user_id",
                table: "notifications",
                columns: new[] { "recipient_user_id", "type", "actor_user_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_user_follows_followee_id_status",
                table: "user_follows");

            migrationBuilder.DropIndex(
                name: "ix_user_follows_follower_id_status",
                table: "user_follows");

            migrationBuilder.DropIndex(
                name: "ix_notifications_recipient_user_id_type_actor_user_id",
                table: "notifications");

            migrationBuilder.DropColumn(
                name: "responded_at",
                table: "user_follows");

            migrationBuilder.DropColumn(
                name: "status",
                table: "user_follows");

            migrationBuilder.CreateIndex(
                name: "ix_user_follows_followee_id",
                table: "user_follows",
                column: "followee_id");
        }
    }
}
