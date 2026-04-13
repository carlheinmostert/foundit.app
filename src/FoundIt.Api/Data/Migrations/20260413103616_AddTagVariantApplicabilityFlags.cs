using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoundIt.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTagVariantApplicabilityFlags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsClothingLabelEligible",
                table: "tag_variants",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsIronOnEligible",
                table: "tag_variants",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsOrderPrintEligible",
                table: "tag_variants",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsPrePrintEligible",
                table: "tag_variants",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsClothingLabelEligible",
                table: "tag_variants");

            migrationBuilder.DropColumn(
                name: "IsIronOnEligible",
                table: "tag_variants");

            migrationBuilder.DropColumn(
                name: "IsOrderPrintEligible",
                table: "tag_variants");

            migrationBuilder.DropColumn(
                name: "IsPrePrintEligible",
                table: "tag_variants");
        }
    }
}
