using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoundIt.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTagModeAndPrePrintBatches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_tags_accounts_AccountId",
                table: "tags");

            migrationBuilder.DropIndex(
                name: "IX_tags_ItemId",
                table: "tags");

            migrationBuilder.AlterColumn<Guid>(
                name: "AccountId",
                table: "tags",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<DateTime>(
                name: "ClaimedAt",
                table: "tags",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Mode",
                table: "tags",
                type: "text",
                nullable: false,
                defaultValue: "SelfPrint");

            // Backfill: every existing tag was created under the legacy custom-print flow,
            // so classify them all as Custom. New rows continue to default to SelfPrint
            // via the column default set above.
            migrationBuilder.Sql("UPDATE tags SET \"Mode\" = 'Custom';");

            migrationBuilder.AddColumn<Guid>(
                name: "PrePrintBatchId",
                table: "tags",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PrintCount",
                table: "tags",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "pre_print_batches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Notes = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true),
                    Quantity = table.Column<int>(type: "integer", nullable: false),
                    RetailSku = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    TagVariantId = table.Column<Guid>(type: "uuid", nullable: true),
                    PrintTemplateId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedByAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    MintedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ManifestExportedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ClaimedCount = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pre_print_batches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_pre_print_batches_print_templates_PrintTemplateId",
                        column: x => x.PrintTemplateId,
                        principalTable: "print_templates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_pre_print_batches_tag_variants_TagVariantId",
                        column: x => x.TagVariantId,
                        principalTable: "tag_variants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "print_sessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    TagId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    StickerCount = table.Column<int>(type: "integer", nullable: false),
                    State = table.Column<string>(type: "text", nullable: false),
                    WatermarkToken = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ReservedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ConfirmedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_print_sessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_print_sessions_accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_print_sessions_items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_print_sessions_tags_TagId",
                        column: x => x.TagId,
                        principalTable: "tags",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_tags_ItemId",
                table: "tags",
                column: "ItemId",
                unique: true,
                filter: "\"ItemId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_tags_Mode_Status",
                table: "tags",
                columns: new[] { "Mode", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_tags_PrePrintBatchId",
                table: "tags",
                column: "PrePrintBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_pre_print_batches_CreatedAt",
                table: "pre_print_batches",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_pre_print_batches_PrintTemplateId",
                table: "pre_print_batches",
                column: "PrintTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_pre_print_batches_Status",
                table: "pre_print_batches",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_pre_print_batches_TagVariantId",
                table: "pre_print_batches",
                column: "TagVariantId");

            migrationBuilder.CreateIndex(
                name: "IX_print_sessions_AccountId",
                table: "print_sessions",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_print_sessions_ItemId",
                table: "print_sessions",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_print_sessions_State_ReservedAt",
                table: "print_sessions",
                columns: new[] { "State", "ReservedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_print_sessions_TagId",
                table: "print_sessions",
                column: "TagId");

            migrationBuilder.AddForeignKey(
                name: "FK_tags_accounts_AccountId",
                table: "tags",
                column: "AccountId",
                principalTable: "accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_tags_pre_print_batches_PrePrintBatchId",
                table: "tags",
                column: "PrePrintBatchId",
                principalTable: "pre_print_batches",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_tags_accounts_AccountId",
                table: "tags");

            migrationBuilder.DropForeignKey(
                name: "FK_tags_pre_print_batches_PrePrintBatchId",
                table: "tags");

            migrationBuilder.DropTable(
                name: "pre_print_batches");

            migrationBuilder.DropTable(
                name: "print_sessions");

            migrationBuilder.DropIndex(
                name: "IX_tags_ItemId",
                table: "tags");

            migrationBuilder.DropIndex(
                name: "IX_tags_Mode_Status",
                table: "tags");

            migrationBuilder.DropIndex(
                name: "IX_tags_PrePrintBatchId",
                table: "tags");

            migrationBuilder.DropColumn(
                name: "ClaimedAt",
                table: "tags");

            migrationBuilder.DropColumn(
                name: "Mode",
                table: "tags");

            migrationBuilder.DropColumn(
                name: "PrePrintBatchId",
                table: "tags");

            migrationBuilder.DropColumn(
                name: "PrintCount",
                table: "tags");

            migrationBuilder.AlterColumn<Guid>(
                name: "AccountId",
                table: "tags",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_tags_ItemId",
                table: "tags",
                column: "ItemId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_tags_accounts_AccountId",
                table: "tags",
                column: "AccountId",
                principalTable: "accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
