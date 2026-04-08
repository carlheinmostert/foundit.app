using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoundIt.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemovePrintTemplateContentFlags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AllowName",
                table: "print_templates");

            migrationBuilder.DropColumn(
                name: "ShowBrandText",
                table: "print_templates");

            migrationBuilder.DropColumn(
                name: "ShowTagline",
                table: "print_templates");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AllowName",
                table: "print_templates",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ShowBrandText",
                table: "print_templates",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ShowTagline",
                table: "print_templates",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }
    }
}
