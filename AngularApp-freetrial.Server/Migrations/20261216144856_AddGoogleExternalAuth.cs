using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AngularApp_freetrial.Server.Migrations;

/// <inheritdoc />
public partial class _20261216144856_AddGoogleExternalAuth : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(
            name: "PasswordHash",
            schema: "identity",
            table: "users",
            type: "character varying(512)",
            maxLength: 512,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(512)",
            oldMaxLength: 512);

        migrationBuilder.AddColumn<string>(
            name: "ExternalProvider",
            schema: "identity",
            table: "users",
            type: "character varying(40)",
            maxLength: 40,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ExternalSubjectId",
            schema: "identity",
            table: "users",
            type: "character varying(128)",
            maxLength: 128,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "ExternalProvider",
            schema: "identity",
            table: "users");

        migrationBuilder.DropColumn(
            name: "ExternalSubjectId",
            schema: "identity",
            table: "users");

        migrationBuilder.AlterColumn<string>(
            name: "PasswordHash",
            schema: "identity",
            table: "users",
            type: "character varying(512)",
            maxLength: 512,
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "character varying(512)",
            oldMaxLength: 512,
            oldNullable: true);
    }
}
