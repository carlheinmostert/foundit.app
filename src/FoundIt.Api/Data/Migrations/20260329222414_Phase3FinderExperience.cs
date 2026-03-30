using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoundIt.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class Phase3FinderExperience : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "UserAgent",
                table: "scan_events",
                newName: "FinderPhotoUrl");

            migrationBuilder.RenameColumn(
                name: "Longitude",
                table: "scan_events",
                newName: "GeoLongitude");

            migrationBuilder.RenameColumn(
                name: "Latitude",
                table: "scan_events",
                newName: "GeoLatitude");

            migrationBuilder.RenameColumn(
                name: "ContactInfo",
                table: "scan_events",
                newName: "FinderContact");

            migrationBuilder.AlterColumn<string>(
                name: "Message",
                table: "scan_events",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FinderName",
                table: "scan_events",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GeoCity",
                table: "scan_events",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GeoCountry",
                table: "scan_events",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsRead",
                table: "scan_events",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "LocationText",
                table: "scan_events",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FinderName",
                table: "scan_events");

            migrationBuilder.DropColumn(
                name: "GeoCity",
                table: "scan_events");

            migrationBuilder.DropColumn(
                name: "GeoCountry",
                table: "scan_events");

            migrationBuilder.DropColumn(
                name: "IsRead",
                table: "scan_events");

            migrationBuilder.DropColumn(
                name: "LocationText",
                table: "scan_events");

            migrationBuilder.RenameColumn(
                name: "GeoLongitude",
                table: "scan_events",
                newName: "Longitude");

            migrationBuilder.RenameColumn(
                name: "GeoLatitude",
                table: "scan_events",
                newName: "Latitude");

            migrationBuilder.RenameColumn(
                name: "FinderPhotoUrl",
                table: "scan_events",
                newName: "UserAgent");

            migrationBuilder.RenameColumn(
                name: "FinderContact",
                table: "scan_events",
                newName: "ContactInfo");

            migrationBuilder.AlterColumn<string>(
                name: "Message",
                table: "scan_events",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);
        }
    }
}
