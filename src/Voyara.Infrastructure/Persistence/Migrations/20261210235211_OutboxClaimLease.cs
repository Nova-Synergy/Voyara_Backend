using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Voyara.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OutboxClaimLease : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ChatMessage_Users_UserId",
                table: "ChatMessage");

            migrationBuilder.DropIndex(
                name: "IX_city_transports_CityId_TransportTypeId",
                table: "city_transports");

            migrationBuilder.AddColumn<Guid>(
                name: "ClaimedBy",
                table: "outbox_messages",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ClaimedUntil",
                table: "outbox_messages",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_outbox_messages_ClaimPredicate",
                table: "outbox_messages",
                columns: new[] { "ProcessedAt", "ClaimedUntil", "NextRetryAt", "OccurredOn" },
                filter: "[ProcessedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_city_transports_CityId_TransportTypeId",
                table: "city_transports",
                columns: new[] { "CityId", "TransportTypeId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.AddForeignKey(
                name: "FK_ChatMessage_Users_UserId",
                table: "ChatMessage",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ChatMessage_Users_UserId",
                table: "ChatMessage");

            migrationBuilder.DropIndex(
                name: "IX_outbox_messages_ClaimPredicate",
                table: "outbox_messages");

            migrationBuilder.DropIndex(
                name: "IX_city_transports_CityId_TransportTypeId",
                table: "city_transports");

            migrationBuilder.DropColumn(
                name: "ClaimedBy",
                table: "outbox_messages");

            migrationBuilder.DropColumn(
                name: "ClaimedUntil",
                table: "outbox_messages");

            migrationBuilder.CreateIndex(
                name: "IX_city_transports_CityId_TransportTypeId",
                table: "city_transports",
                columns: new[] { "CityId", "TransportTypeId" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.AddForeignKey(
                name: "FK_ChatMessage_Users_UserId",
                table: "ChatMessage",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
