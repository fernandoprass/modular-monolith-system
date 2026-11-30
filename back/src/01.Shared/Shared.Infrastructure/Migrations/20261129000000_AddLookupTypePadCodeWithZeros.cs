using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shared.Infrastructure.Migrations
{
    public partial class AddLookupTypePadCodeWithZeros : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "pad_code_with_zeros",
                schema: "shared",
                table: "lookup_types",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddCheckConstraint(
                name: "ck_lookup_types_pad_code_with_zeros",
                schema: "shared",
                table: "lookup_types",
                sql: "NOT pad_code_with_zeros OR (code_format = 2 AND code_padding_width IS NOT NULL)");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_lookup_types_pad_code_with_zeros",
                schema: "shared",
                table: "lookup_types");

            migrationBuilder.DropColumn(
                name: "pad_code_with_zeros",
                schema: "shared",
                table: "lookup_types");
        }
    }
}
