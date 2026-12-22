using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddNumberAndPassphrase : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "NumberValue",
                schema: "portal",
                table: "credential_values",
                type: "numeric(28,6)",
                precision: 28,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PassphraseSecretName",
                schema: "portal",
                table: "credential_values",
                type: "character varying(127)",
                maxLength: 127,
                nullable: true);

            // Numbers already received move to the new column. Type 4 is Number; secret ones have no text here.
            // A value numeric(28,6) could not hold exactly stays as text, which is still read.
            migrationBuilder.Sql("""
                UPDATE portal.credential_values v
                SET "NumberValue" = replace(btrim(v."Text"), ',', '')::numeric, "Text" = NULL
                FROM portal.credential_fields f
                WHERE f."Id" = v."FieldId"
                  AND (f."Spec"->>'type')::int = 4
                  AND btrim(v."Text") ~ '^[+-]?[0-9][0-9,]{0,20}([.][0-9]{1,6})?$';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE portal.credential_values
                SET "Text" = trim_scale("NumberValue")::text
                WHERE "NumberValue" IS NOT NULL;
                """);

            migrationBuilder.DropColumn(
                name: "NumberValue",
                schema: "portal",
                table: "credential_values");

            migrationBuilder.DropColumn(
                name: "PassphraseSecretName",
                schema: "portal",
                table: "credential_values");
        }
    }
}
