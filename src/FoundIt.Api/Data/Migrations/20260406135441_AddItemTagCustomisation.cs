using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoundIt.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddItemTagCustomisation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CustomCtaText",
                table: "items",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ShowSurnameOnTag",
                table: "items",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CustomCtaText",
                table: "items");

            migrationBuilder.DropColumn(
                name: "ShowSurnameOnTag",
                table: "items");
        }
    }
}
