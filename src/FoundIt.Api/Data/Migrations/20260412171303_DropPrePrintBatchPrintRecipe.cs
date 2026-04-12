using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoundIt.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class DropPrePrintBatchPrintRecipe : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CellHeightMm",
                table: "pre_print_batches");

            migrationBuilder.DropColumn(
                name: "CellWidthMm",
                table: "pre_print_batches");

            migrationBuilder.DropColumn(
                name: "Cols",
                table: "pre_print_batches");

            migrationBuilder.DropColumn(
                name: "HorizontalGapMm",
                table: "pre_print_batches");

            migrationBuilder.DropColumn(
                name: "LeftMarginMm",
                table: "pre_print_batches");

            migrationBuilder.DropColumn(
                name: "Orientation",
                table: "pre_print_batches");

            migrationBuilder.DropColumn(
                name: "PaperHeightMm",
                table: "pre_print_batches");

            migrationBuilder.DropColumn(
                name: "PaperWidthMm",
                table: "pre_print_batches");

            migrationBuilder.DropColumn(
                name: "Rows",
                table: "pre_print_batches");

            migrationBuilder.DropColumn(
                name: "Shape",
                table: "pre_print_batches");

            migrationBuilder.DropColumn(
                name: "TopMarginMm",
                table: "pre_print_batches");

            migrationBuilder.DropColumn(
                name: "VerticalGapMm",
                table: "pre_print_batches");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CellHeightMm",
                table: "pre_print_batches",
                type: "numeric",
                nullable: false,
                defaultValue: 40m);

            migrationBuilder.AddColumn<decimal>(
                name: "CellWidthMm",
                table: "pre_print_batches",
                type: "numeric",
                nullable: false,
                defaultValue: 40m);

            migrationBuilder.AddColumn<int>(
                name: "Cols",
                table: "pre_print_batches",
                type: "integer",
                nullable: false,
                defaultValue: 4);

            migrationBuilder.AddColumn<decimal>(
                name: "HorizontalGapMm",
                table: "pre_print_batches",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "LeftMarginMm",
                table: "pre_print_batches",
                type: "numeric",
                nullable: false,
                defaultValue: 8m);

            migrationBuilder.AddColumn<string>(
                name: "Orientation",
                table: "pre_print_batches",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "Portrait");

            migrationBuilder.AddColumn<decimal>(
                name: "PaperHeightMm",
                table: "pre_print_batches",
                type: "numeric",
                nullable: false,
                defaultValue: 297m);

            migrationBuilder.AddColumn<decimal>(
                name: "PaperWidthMm",
                table: "pre_print_batches",
                type: "numeric",
                nullable: false,
                defaultValue: 210m);

            migrationBuilder.AddColumn<int>(
                name: "Rows",
                table: "pre_print_batches",
                type: "integer",
                nullable: false,
                defaultValue: 6);

            migrationBuilder.AddColumn<string>(
                name: "Shape",
                table: "pre_print_batches",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "Square");

            migrationBuilder.AddColumn<decimal>(
                name: "TopMarginMm",
                table: "pre_print_batches",
                type: "numeric",
                nullable: false,
                defaultValue: 8m);

            migrationBuilder.AddColumn<decimal>(
                name: "VerticalGapMm",
                table: "pre_print_batches",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);
        }
    }
}
