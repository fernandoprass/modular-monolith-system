using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Contacts.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PersonAddress : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // InitialCreate used UUIDs, although its snapshot already described the enum.
            migrationBuilder.Sql("""
                DO $contacts$
                BEGIN
                    IF NOT EXISTS (SELECT FROM information_schema.columns
                        WHERE table_schema = 'contacts' AND table_name = 'people' AND column_name = 'document_type') THEN
                        IF EXISTS (SELECT FROM contacts.people) THEN
                            RAISE EXCEPTION 'Map existing contacts.people.document_type_id values to document_type (smallint) before migrating.';
                        END IF;
                        ALTER TABLE contacts.people ADD COLUMN document_type smallint NOT NULL;
                    END IF;
                    IF EXISTS (SELECT FROM information_schema.columns
                        WHERE table_schema = 'contacts' AND table_name = 'people' AND column_name = 'document_type_id') THEN
                        ALTER TABLE contacts.people ALTER COLUMN document_type_id DROP NOT NULL;
                    END IF;
                END $contacts$;
                """);

            migrationBuilder.CreateTable(
                name: "addresses",
                schema: "contacts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    street = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    complement = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    neighborhood = table.Column<string>(type: "text", nullable: false),
                    postal_code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    country_lkp_id = table.Column<Guid>(type: "uuid", nullable: false),
                    country_subdivision_lkp_id = table.Column<Guid>(type: "uuid", nullable: false),
                    city_lkp_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_addresses", x => x.id);
                    table.ForeignKey(
                        name: "fk_addresses_people_person_id",
                        column: x => x.person_id,
                        principalSchema: "contacts",
                        principalTable: "people",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "ix_people_organization_id_document_type",
                schema: "contacts",
                table: "people",
                columns: new[] { "organization_id", "document_type" });

            migrationBuilder.CreateIndex(
                name: "ix_addresses_person_id",
                schema: "contacts",
                table: "addresses",
                column: "person_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "addresses",
                schema: "contacts");

            migrationBuilder.DropIndex(
                name: "ix_people_organization_id_document_type",
                schema: "contacts",
                table: "people");
        }
    }
}
