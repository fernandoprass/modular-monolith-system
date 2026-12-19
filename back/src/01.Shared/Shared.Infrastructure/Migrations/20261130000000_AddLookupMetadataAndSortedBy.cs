using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shared.Infrastructure.Migrations
{
    public partial class AddLookupMetadataAndSortedBy : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<JsonDocument>(
                name: "metadata", schema: "shared", table: "lookups",
                type: "jsonb", nullable: true);

            migrationBuilder.AddColumn<JsonDocument>(
                name: "metadata_schema", schema: "shared", table: "lookup_types",
                type: "jsonb", nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "sorted_by", schema: "shared", table: "lookup_types",
                type: "smallint", nullable: false, defaultValue: (byte)1);

            migrationBuilder.AddCheckConstraint(
                name: "ck_lookup_types_sorted_by", schema: "shared", table: "lookup_types",
                sql: "sorted_by IN (1, 2)");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_lookup_types_sorted_by", schema: "shared", table: "lookup_types");

            migrationBuilder.DropColumn(name: "sorted_by", schema: "shared", table: "lookup_types");
            migrationBuilder.DropColumn(name: "metadata_schema", schema: "shared", table: "lookup_types");
            migrationBuilder.DropColumn(name: "metadata", schema: "shared", table: "lookups");
        }
    }
}
