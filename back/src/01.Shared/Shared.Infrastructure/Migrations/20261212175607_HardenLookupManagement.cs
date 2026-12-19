using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shared.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class HardenLookupManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_lookups_type_organization_id",
                schema: "shared",
                table: "lookups");

            migrationBuilder.DropIndex(
                name: "ix_lookup_translations_lookup_id_language_code_code",
                schema: "shared",
                table: "lookup_translations");

            migrationBuilder.AddColumn<long>(
                name: "revision",
                schema: "shared",
                table: "lookups",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.CreateIndex(
                name: "ix_lookups_type_parent_id_organization_id_code",
                schema: "shared",
                table: "lookups",
                columns: new[] { "type", "parent_id", "organization_id", "code" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "ix_lookup_translations_lookup_id_language_code",
                schema: "shared",
                table: "lookup_translations",
                columns: new[] { "lookup_id", "language_code" },
                unique: true);

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_lookups_type_parent_id_organization_id_code",
                schema: "shared",
                table: "lookups");

            migrationBuilder.DropIndex(
                name: "ix_lookup_translations_lookup_id_language_code",
                schema: "shared",
                table: "lookup_translations");

            migrationBuilder.DropColumn(
                name: "revision",
                schema: "shared",
                table: "lookups");

            migrationBuilder.CreateIndex(
                name: "ix_lookups_type_organization_id",
                schema: "shared",
                table: "lookups",
                columns: new[] { "type", "organization_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_lookup_translations_lookup_id_language_code_code",
                schema: "shared",
                table: "lookup_translations",
                columns: new[] { "lookup_id", "language_code", "code" },
                unique: true);
        }
    }
}
