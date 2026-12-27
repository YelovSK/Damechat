using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Damechat.Server.Data.Migrations;

/// <inheritdoc />
public partial class _20261227191324_CharacterSillyTavernFile : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "SillyTavernFile",
            table: "Characters",
            type: "TEXT",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "SillyTavernFile",
            table: "Characters");
    }
}
