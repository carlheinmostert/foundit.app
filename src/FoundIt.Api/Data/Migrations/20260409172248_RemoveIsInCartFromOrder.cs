using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoundIt.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveIsInCartFromOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsInCart",
                table: "orders");

            // CreditBundleId, index, and FK may already exist from another branch
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='order_items' AND column_name='CreditBundleId') THEN
                        ALTER TABLE order_items ADD COLUMN "CreditBundleId" uuid;
                    END IF;
                END $$;
                """);

            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF NOT EXISTS (SELECT 1 FROM pg_indexes WHERE indexname='IX_order_items_CreditBundleId') THEN
                        CREATE INDEX "IX_order_items_CreditBundleId" ON order_items ("CreditBundleId");
                    END IF;
                END $$;
                """);

            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF NOT EXISTS (SELECT 1 FROM information_schema.table_constraints WHERE constraint_name='FK_order_items_credit_bundles_CreditBundleId') THEN
                        ALTER TABLE order_items ADD CONSTRAINT "FK_order_items_credit_bundles_CreditBundleId"
                            FOREIGN KEY ("CreditBundleId") REFERENCES credit_bundles ("Id");
                    END IF;
                END $$;
                """);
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

            migrationBuilder.AddColumn<bool>(
                name: "IsInCart",
                table: "orders",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }
    }
}
