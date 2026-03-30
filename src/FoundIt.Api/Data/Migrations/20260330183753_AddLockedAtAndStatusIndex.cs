using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoundIt.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLockedAtAndStatusIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // LockedAt was added to the model but missing from prior migrations.
            // Guard: only add if the column doesn't already exist (dev DB may have it).
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1 FROM information_schema.columns
                        WHERE table_name = 'items' AND column_name = 'LockedAt'
                    ) THEN
                        ALTER TABLE items ADD COLUMN "LockedAt" timestamp with time zone NULL;
                    END IF;
                END $$;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_items_Status",
                table: "items",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_items_Status",
                table: "items");

            migrationBuilder.DropColumn(
                name: "LockedAt",
                table: "items");
        }
    }
}
