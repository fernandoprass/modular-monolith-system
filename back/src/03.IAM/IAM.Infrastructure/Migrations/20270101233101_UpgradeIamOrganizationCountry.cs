using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IAM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpgradeIamOrganizationCountry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_roles_name_organization_id",
                schema: "iam",
                table: "roles");

            migrationBuilder.DropColumn(
                name: "type",
                schema: "iam",
                table: "organizations");

            migrationBuilder.AlterColumn<string>(
                name: "language",
                schema: "iam",
                table: "users",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "en-US",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldDefaultValue: "en");

            // Some installations already have these columns without corresponding migration records.
            migrationBuilder.Sql("""
                ALTER TABLE iam.users ADD COLUMN IF NOT EXISTS is_support_user boolean NOT NULL DEFAULT false;
                ALTER TABLE iam.users ALTER COLUMN is_support_user SET DEFAULT false,
                    ALTER COLUMN is_support_user SET NOT NULL;
                ALTER TABLE iam.user_roles ADD COLUMN IF NOT EXISTS starts_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP;
                ALTER TABLE iam.user_roles ALTER COLUMN starts_at SET DEFAULT CURRENT_TIMESTAMP,
                    ALTER COLUMN starts_at SET NOT NULL;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "default_language",
                schema: "iam",
                table: "organizations",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "en-US",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldDefaultValue: "en");

            migrationBuilder.AddColumn<Guid>(
                name: "country_lkp_id",
                schema: "iam",
                table: "organizations",
                type: "uuid",
                nullable: true);

            // Empty IAM databases can be migrated before Shared is seeded.
            migrationBuilder.Sql("""
                DO $backfill$
                DECLARE
                    usa_id uuid;
                BEGIN
                    IF EXISTS (SELECT 1 FROM iam.organizations) THEN
                        SELECT id INTO STRICT usa_id
                        FROM shared.lookups
                        WHERE type = 'country' AND code = 'USA' AND is_active
                            AND parent_id IS NULL AND organization_id IS NULL;

                        UPDATE iam.organizations SET country_lkp_id = usa_id WHERE country_lkp_id IS NULL;
                    END IF;
                END $backfill$;
                ALTER TABLE iam.organizations ALTER COLUMN country_lkp_id SET NOT NULL;
                """);

            migrationBuilder.CreateIndex(
                name: "ix_roles_name",
                schema: "iam",
                table: "roles",
                column: "name");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_roles_name",
                schema: "iam",
                table: "roles");

            migrationBuilder.DropColumn(
                name: "is_support_user",
                schema: "iam",
                table: "users");

            migrationBuilder.DropColumn(
                name: "starts_at",
                schema: "iam",
                table: "user_roles");

            migrationBuilder.DropColumn(
                name: "country_lkp_id",
                schema: "iam",
                table: "organizations");

            migrationBuilder.AlterColumn<string>(
                name: "language",
                schema: "iam",
                table: "users",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "en",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldDefaultValue: "en-US");

            migrationBuilder.AlterColumn<string>(
                name: "default_language",
                schema: "iam",
                table: "organizations",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "en",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldDefaultValue: "en-US");

            migrationBuilder.AddColumn<byte>(
                name: "type",
                schema: "iam",
                table: "organizations",
                type: "smallint",
                nullable: false,
                defaultValue: (byte)1);

            migrationBuilder.CreateIndex(
                name: "ix_roles_name_organization_id",
                schema: "iam",
                table: "roles",
                columns: new[] { "name", "organization_id" },
                unique: true);
        }
    }
}
