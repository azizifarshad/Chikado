using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chikado.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTimedPerProfileGiftReservations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "action_kind",
                table: "notifications",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "action_response",
                table: "notifications",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "reservation_id",
                table: "notifications",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "follow_up_sent_at",
                table: "gift_reservations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "owner_confirmed_receipt",
                table: "gift_reservations",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "owner_id",
                table: "gift_reservations",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<bool>(
                name: "reserver_confirmed_purchase",
                table: "gift_reservations",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "target_date",
                table: "gift_reservations",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.Sql("""
                UPDATE gift_reservations AS r
                SET owner_id = w.owner_id,
                    target_date = CASE
                        WHEN r.status = 'Active' THEN ((CURRENT_TIMESTAMP AT TIME ZONE 'Asia/Tehran')::date + 7)
                        ELSE (r.created_at AT TIME ZONE 'Asia/Tehran')::date
                    END
                FROM wishlist_items AS wi
                INNER JOIN wishlists AS w ON w.id = wi.wishlist_id
                WHERE r.wishlist_item_id = wi.id;

                WITH ranked_active AS (
                    SELECT id,
                           ROW_NUMBER() OVER (
                               PARTITION BY owner_id, reserver_id
                               ORDER BY created_at DESC, id DESC
                           ) AS rn
                    FROM gift_reservations
                    WHERE status = 'Active'
                )
                UPDATE gift_reservations AS r
                SET status = 'Expired'
                FROM ranked_active AS ra
                WHERE r.id = ra.id AND ra.rn > 1;
                """);

            migrationBuilder.CreateIndex(
                name: "ix_notifications_reservation_id",
                table: "notifications",
                column: "reservation_id");

            migrationBuilder.CreateIndex(
                name: "ix_gift_reservations_owner_id_reserver_id",
                table: "gift_reservations",
                columns: new[] { "owner_id", "reserver_id" },
                unique: true,
                filter: "status = 'Active'");

            migrationBuilder.CreateIndex(
                name: "ix_gift_reservations_status_target_date",
                table: "gift_reservations",
                columns: new[] { "status", "target_date" });

            migrationBuilder.AddForeignKey(
                name: "fk_gift_reservations_users_owner_id",
                table: "gift_reservations",
                column: "owner_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_notifications_gift_reservations_reservation_id",
                table: "notifications",
                column: "reservation_id",
                principalTable: "gift_reservations",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_gift_reservations_users_owner_id",
                table: "gift_reservations");

            migrationBuilder.DropForeignKey(
                name: "fk_notifications_gift_reservations_reservation_id",
                table: "notifications");

            migrationBuilder.DropIndex(
                name: "ix_notifications_reservation_id",
                table: "notifications");

            migrationBuilder.DropIndex(
                name: "ix_gift_reservations_owner_id_reserver_id",
                table: "gift_reservations");

            migrationBuilder.DropIndex(
                name: "ix_gift_reservations_status_target_date",
                table: "gift_reservations");

            migrationBuilder.DropColumn(
                name: "action_kind",
                table: "notifications");

            migrationBuilder.DropColumn(
                name: "action_response",
                table: "notifications");

            migrationBuilder.DropColumn(
                name: "reservation_id",
                table: "notifications");

            migrationBuilder.DropColumn(
                name: "follow_up_sent_at",
                table: "gift_reservations");

            migrationBuilder.DropColumn(
                name: "owner_confirmed_receipt",
                table: "gift_reservations");

            migrationBuilder.DropColumn(
                name: "owner_id",
                table: "gift_reservations");

            migrationBuilder.DropColumn(
                name: "reserver_confirmed_purchase",
                table: "gift_reservations");

            migrationBuilder.DropColumn(
                name: "target_date",
                table: "gift_reservations");
        }
    }
}
