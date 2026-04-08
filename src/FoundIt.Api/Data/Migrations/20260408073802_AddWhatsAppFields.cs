using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoundIt.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddWhatsAppFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "WhatsAppError",
                table: "notifications",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhatsAppMessageId",
                table: "notifications",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhatsAppStatus",
                table: "notifications",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "WhatsAppStatusAt",
                table: "notifications",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhatsAppNumber",
                table: "accounts",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "WhatsAppOptIn",
                table: "accounts",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "WhatsAppOptInAt",
                table: "accounts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "WhatsAppVerified",
                table: "accounts",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "WhatsAppVerifiedAt",
                table: "accounts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhatsAppVerifyCode",
                table: "accounts",
                type: "character varying(6)",
                maxLength: 6,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "WhatsAppVerifyCodeExpiresAt",
                table: "accounts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_notifications_WhatsAppMessageId",
                table: "notifications",
                column: "WhatsAppMessageId",
                filter: "\"WhatsAppMessageId\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_notifications_WhatsAppMessageId",
                table: "notifications");

            migrationBuilder.DropColumn(
                name: "WhatsAppError",
                table: "notifications");

            migrationBuilder.DropColumn(
                name: "WhatsAppMessageId",
                table: "notifications");

            migrationBuilder.DropColumn(
                name: "WhatsAppStatus",
                table: "notifications");

            migrationBuilder.DropColumn(
                name: "WhatsAppStatusAt",
                table: "notifications");

            migrationBuilder.DropColumn(
                name: "WhatsAppNumber",
                table: "accounts");

            migrationBuilder.DropColumn(
                name: "WhatsAppOptIn",
                table: "accounts");

            migrationBuilder.DropColumn(
                name: "WhatsAppOptInAt",
                table: "accounts");

            migrationBuilder.DropColumn(
                name: "WhatsAppVerified",
                table: "accounts");

            migrationBuilder.DropColumn(
                name: "WhatsAppVerifiedAt",
                table: "accounts");

            migrationBuilder.DropColumn(
                name: "WhatsAppVerifyCode",
                table: "accounts");

            migrationBuilder.DropColumn(
                name: "WhatsAppVerifyCodeExpiresAt",
                table: "accounts");
        }
    }
}
