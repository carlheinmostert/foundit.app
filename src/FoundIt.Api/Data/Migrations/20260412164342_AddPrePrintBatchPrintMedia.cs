using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoundIt.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPrePrintBatchPrintMedia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PrintMediaStatus",
                table: "pre_print_batches",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PrintMediaUrl",
                table: "pre_print_batches",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PrintMediaStatus",
                table: "pre_print_batches");

            migrationBuilder.DropColumn(
                name: "PrintMediaUrl",
                table: "pre_print_batches");
        }
    }
}
