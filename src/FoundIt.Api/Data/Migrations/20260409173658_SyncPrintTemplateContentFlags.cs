using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoundIt.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class SyncPrintTemplateContentFlags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // These columns may already have been dropped by another branch's migration
            migrationBuilder.Sql("""
                ALTER TABLE print_templates DROP COLUMN IF EXISTS "AllowName";
                ALTER TABLE print_templates DROP COLUMN IF EXISTS "ShowBrandText";
                ALTER TABLE print_templates DROP COLUMN IF EXISTS "ShowTagline";
                """);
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
