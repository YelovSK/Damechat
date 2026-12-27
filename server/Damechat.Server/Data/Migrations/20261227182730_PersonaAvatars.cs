using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Damechat.Server.Data.Migrations;

/// <inheritdoc />
public partial class _20261227182730_PersonaAvatars : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "CharacterAvatars",
            columns: table => new
            {
                CharacterId = table.Column<int>(type: "INTEGER", nullable: false),
                ContentType = table.Column<string>(type: "TEXT", nullable: false),
                Data = table.Column<byte[]>(type: "BLOB", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CharacterAvatars", x => x.CharacterId);
                table.ForeignKey(
                    name: "FK_CharacterAvatars_Characters_CharacterId",
                    column: x => x.CharacterId,
                    principalTable: "Characters",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "PersonaAvatars",
            columns: table => new
            {
                PersonaId = table.Column<int>(type: "INTEGER", nullable: false),
                ContentType = table.Column<string>(type: "TEXT", nullable: false),
                Data = table.Column<byte[]>(type: "BLOB", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PersonaAvatars", x => x.PersonaId);
                table.ForeignKey(
                    name: "FK_PersonaAvatars_Personas_PersonaId",
                    column: x => x.PersonaId,
                    principalTable: "Personas",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.Sql(
            """
            INSERT INTO CharacterAvatars (CharacterId, ContentType, Data, UpdatedAt)
            SELECT CharacterId, ContentType, Data, datetime('now') FROM Avatars;
            """);

        migrationBuilder.DropTable(
            name: "Avatars");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "PersonaAvatars");

        migrationBuilder.CreateTable(
            name: "Avatars",
            columns: table => new
            {
                CharacterId = table.Column<int>(type: "INTEGER", nullable: false),
                ContentType = table.Column<string>(type: "TEXT", nullable: false),
                Data = table.Column<byte[]>(type: "BLOB", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Avatars", x => x.CharacterId);
                table.ForeignKey(
                    name: "FK_Avatars_Characters_CharacterId",
                    column: x => x.CharacterId,
                    principalTable: "Characters",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.Sql(
            """
            INSERT INTO Avatars (CharacterId, ContentType, Data)
            SELECT CharacterId, ContentType, Data FROM CharacterAvatars;
            """);

        migrationBuilder.DropTable(
            name: "CharacterAvatars");
    }
}
