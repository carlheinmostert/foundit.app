using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoundIt.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTrialTagFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ExpiresAt",
                table: "tags",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "GracePeriodEndsAt",
                table: "tags",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsTrialTag",
                table: "tags",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "TrialReportLimit",
                table: "tags",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TrialScanLimit",
                table: "tags",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "HasUsedTrialTag",
                table: "accounts",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExpiresAt",
                table: "tags");

            migrationBuilder.DropColumn(
                name: "GracePeriodEndsAt",
                table: "tags");

            migrationBuilder.DropColumn(
                name: "IsTrialTag",
                table: "tags");

            migrationBuilder.DropColumn(
                name: "TrialReportLimit",
                table: "tags");

            migrationBuilder.DropColumn(
                name: "TrialScanLimit",
                table: "tags");

            migrationBuilder.DropColumn(
                name: "HasUsedTrialTag",
                table: "accounts");
        }
    }
}
