using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoundIt.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ShortenTagOpaqueIds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Re-generate all existing OpaqueIds to 7-char unambiguous format.
            // Pre-launch dev data only — safe to overwrite.
            migrationBuilder.Sql(@"
                UPDATE tags
                SET ""OpaqueId"" =
                    substr('2345679ABCDEFGHJKLMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz', floor(random() * 53 + 1)::int, 1) ||
                    substr('2345679ABCDEFGHJKLMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz', floor(random() * 53 + 1)::int, 1) ||
                    substr('2345679ABCDEFGHJKLMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz', floor(random() * 53 + 1)::int, 1) ||
                    substr('2345679ABCDEFGHJKLMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz', floor(random() * 53 + 1)::int, 1) ||
                    substr('2345679ABCDEFGHJKLMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz', floor(random() * 53 + 1)::int, 1) ||
                    substr('2345679ABCDEFGHJKLMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz', floor(random() * 53 + 1)::int, 1) ||
                    substr('2345679ABCDEFGHJKLMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz', floor(random() * 53 + 1)::int, 1)
            ");

            migrationBuilder.AlterColumn<string>(
                name: "OpaqueId",
                table: "tags",
                type: "character varying(7)",
                maxLength: 7,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(21)",
                oldMaxLength: 21);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "OpaqueId",
                table: "tags",
                type: "character varying(21)",
                maxLength: 21,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(7)",
                oldMaxLength: 7);
        }
    }
}
