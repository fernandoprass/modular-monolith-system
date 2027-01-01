using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shared.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MoveLookupTypesToCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $catalog$
                BEGIN
                    LOCK TABLE shared.lookup_types IN ACCESS EXCLUSIVE MODE;
                    IF EXISTS (
                        SELECT 1 FROM shared.lookup_types
                        WHERE type NOT IN ('country', 'country-subdivision')
                           OR parent_type IS DISTINCT FROM CASE WHEN type = 'country-subdivision' THEN 'country' END
                           OR code_max_length <> CASE WHEN type = 'country' THEN 3 ELSE 2 END
                           OR allow_tenant_edit OR code_format <> 1 OR code_generation_mode <> 1
                           OR code_padding_width IS NOT NULL OR pad_code_with_zeros
                           OR metadata_schema IS NOT NULL OR show_code OR sorted_by <> 1
                    ) THEN
                        RAISE EXCEPTION 'Custom lookup types or settings found. Reconcile them with LookupTypeCatalog before migrating.';
                    END IF;
                END $catalog$;
                """);

            migrationBuilder.DropTable(
                name: "lookup_types",
                schema: "shared");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "lookup_types",
                schema: "shared",
                columns: table => new
                {
                    type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    allow_tenant_edit = table.Column<bool>(type: "boolean", nullable: false),
                    code_format = table.Column<byte>(type: "smallint", nullable: false),
                    code_generation_mode = table.Column<byte>(type: "smallint", nullable: false),
                    code_max_length = table.Column<int>(type: "integer", nullable: false),
                    code_padding_width = table.Column<int>(type: "integer", nullable: true),
                    metadata_schema = table.Column<JsonDocument>(type: "jsonb", nullable: true),
                    pad_code_with_zeros = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    parent_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    show_code = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    sorted_by = table.Column<byte>(type: "smallint", nullable: false, defaultValue: (byte)1)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lookup_types", x => x.type);
                    table.CheckConstraint("ck_lookup_types_code_format", "code_format IN (1, 2)");
                    table.CheckConstraint("ck_lookup_types_code_generation_mode", "code_generation_mode IN (1, 2, 3)");
                    table.CheckConstraint("ck_lookup_types_code_max_length", "code_max_length > 0 AND code_max_length <= 100");
                    table.CheckConstraint("ck_lookup_types_code_padding_width", "code_padding_width IS NULL OR (code_padding_width > 0 AND code_padding_width <= code_max_length)");
                    table.CheckConstraint("ck_lookup_types_pad_code_with_zeros", "NOT pad_code_with_zeros OR (code_format = 2 AND code_padding_width IS NOT NULL)");
                    table.CheckConstraint("ck_lookup_types_sorted_by", "sorted_by IN (1, 2)");
                    table.CheckConstraint("ck_lookup_types_type", "type <> '' AND type = lower(btrim(type))");
                    table.ForeignKey(
                        name: "fk_lookup_types_lookup_types_parent_type",
                        column: x => x.parent_type,
                        principalSchema: "shared",
                        principalTable: "lookup_types",
                        principalColumn: "type",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_lookup_types_parent_type",
                schema: "shared",
                table: "lookup_types",
                column: "parent_type");

            migrationBuilder.Sql("""
                INSERT INTO shared.lookup_types
                    (type, parent_type, allow_tenant_edit, code_format, code_generation_mode, code_max_length)
                VALUES ('country', NULL, false, 1, 1, 3),
                       ('country-subdivision', 'country', false, 1, 1, 2);
                """);
        }
    }
}
