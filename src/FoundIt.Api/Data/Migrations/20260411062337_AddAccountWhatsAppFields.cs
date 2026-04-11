using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoundIt.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountWhatsAppFields : Migration
    {
        // Idempotent: some dev databases already have these columns from an
        // earlier WIP state of PR #56 where the snapshot drifted. Fresh CI
        // databases need the columns created. Use ADD COLUMN IF NOT EXISTS
        // so both paths end up with the same schema.
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE accounts ADD COLUMN IF NOT EXISTS "WhatsAppNumber" character varying(20) NULL;
                ALTER TABLE accounts ADD COLUMN IF NOT EXISTS "WhatsAppOptIn" boolean NOT NULL DEFAULT false;
                ALTER TABLE accounts ADD COLUMN IF NOT EXISTS "WhatsAppOptInAt" timestamp with time zone NULL;
                ALTER TABLE accounts ADD COLUMN IF NOT EXISTS "WhatsAppVerified" boolean NOT NULL DEFAULT false;
                ALTER TABLE accounts ADD COLUMN IF NOT EXISTS "WhatsAppVerifiedAt" timestamp with time zone NULL;
                ALTER TABLE accounts ADD COLUMN IF NOT EXISTS "WhatsAppVerifyCode" character varying(6) NULL;
                ALTER TABLE accounts ADD COLUMN IF NOT EXISTS "WhatsAppVerifyCodeExpiresAt" timestamp with time zone NULL;
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE accounts DROP COLUMN IF EXISTS "WhatsAppNumber";
                ALTER TABLE accounts DROP COLUMN IF EXISTS "WhatsAppOptIn";
                ALTER TABLE accounts DROP COLUMN IF EXISTS "WhatsAppOptInAt";
                ALTER TABLE accounts DROP COLUMN IF EXISTS "WhatsAppVerified";
                ALTER TABLE accounts DROP COLUMN IF EXISTS "WhatsAppVerifiedAt";
                ALTER TABLE accounts DROP COLUMN IF EXISTS "WhatsAppVerifyCode";
                ALTER TABLE accounts DROP COLUMN IF EXISTS "WhatsAppVerifyCodeExpiresAt";
                """);
        }
    }
}
