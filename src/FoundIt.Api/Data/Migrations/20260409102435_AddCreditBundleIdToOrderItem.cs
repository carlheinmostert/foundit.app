using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoundIt.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCreditBundleIdToOrderItem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CreditBundleId",
                table: "order_items",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_order_items_CreditBundleId",
                table: "order_items",
                column: "CreditBundleId");

            migrationBuilder.AddForeignKey(
                name: "FK_order_items_credit_bundles_CreditBundleId",
                table: "order_items",
                column: "CreditBundleId",
                principalTable: "credit_bundles",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_order_items_credit_bundles_CreditBundleId",
                table: "order_items");

            migrationBuilder.DropIndex(
                name: "IX_order_items_CreditBundleId",
                table: "order_items");

            migrationBuilder.DropColumn(
                name: "CreditBundleId",
                table: "order_items");
        }
    }
}
