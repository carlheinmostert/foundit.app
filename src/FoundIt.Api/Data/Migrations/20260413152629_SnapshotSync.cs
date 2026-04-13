using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoundIt.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class SnapshotSync : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Idempotent — these columns may already exist from the worktree branch
            migrationBuilder.Sql("""
                ALTER TABLE tags ADD COLUMN IF NOT EXISTS "ExpiresAt" timestamp with time zone;
                ALTER TABLE tags ADD COLUMN IF NOT EXISTS "GracePeriodEndsAt" timestamp with time zone;
                ALTER TABLE tags ADD COLUMN IF NOT EXISTS "IsTrialTag" boolean NOT NULL DEFAULT false;
                ALTER TABLE tags ADD COLUMN IF NOT EXISTS "TrialScanLimit" integer;
                ALTER TABLE tags ADD COLUMN IF NOT EXISTS "TrialReportLimit" integer;
                ALTER TABLE accounts ADD COLUMN IF NOT EXISTS "HasUsedTrialTag" boolean NOT NULL DEFAULT false;
            """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "ExpiresAt", table: "tags");
            migrationBuilder.DropColumn(name: "GracePeriodEndsAt", table: "tags");
            migrationBuilder.DropColumn(name: "IsTrialTag", table: "tags");
            migrationBuilder.DropColumn(name: "TrialScanLimit", table: "tags");
            migrationBuilder.DropColumn(name: "TrialReportLimit", table: "tags");
            migrationBuilder.DropColumn(name: "HasUsedTrialTag", table: "accounts");
        }
    }
}
