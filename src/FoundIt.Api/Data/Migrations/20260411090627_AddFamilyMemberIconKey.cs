using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoundIt.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFamilyMemberIconKey : Migration
    {
        // Idempotent: `ADD COLUMN IF NOT EXISTS` so fresh CI Postgres and any
        // dev database that already had the column (from an earlier WIP run)
        // both converge on the same schema without `column already exists`
        // errors on startup.
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE family_members ADD COLUMN IF NOT EXISTS "IconKey" character varying(32) NULL;
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE family_members DROP COLUMN IF EXISTS "IconKey";
                """);
        }
    }
}
