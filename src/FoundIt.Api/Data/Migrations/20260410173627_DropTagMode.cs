using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoundIt.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class DropTagMode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_tags_Mode_Status",
                table: "tags");

            migrationBuilder.DropColumn(
                name: "Mode",
                table: "tags");

            migrationBuilder.CreateIndex(
                name: "IX_tags_Status",
                table: "tags",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_tags_Status",
                table: "tags");

            migrationBuilder.AddColumn<string>(
                name: "Mode",
                table: "tags",
                type: "text",
                nullable: false,
                defaultValue: "SelfPrint");

            migrationBuilder.CreateIndex(
                name: "IX_tags_Mode_Status",
                table: "tags",
                columns: new[] { "Mode", "Status" });
        }
    }
}
