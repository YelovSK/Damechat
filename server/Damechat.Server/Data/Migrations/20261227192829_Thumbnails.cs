using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Damechat.Server.Data.Migrations;

/// <inheritdoc />
public partial class _20261227192829_Thumbnails : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        MoveDataToTheEnd(migrationBuilder, "CharacterAvatars", "CharacterId", "Characters");
        MoveDataToTheEnd(migrationBuilder, "PersonaAvatars", "PersonaId", "Personas");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Thumbnail",
            table: "PersonaAvatars");

        migrationBuilder.DropColumn(
            name: "Thumbnail",
            table: "CharacterAvatars");
    }

    /// <summary>
    /// Adds the thumbnail column on the way. SQLite reads through everything stored before a column to get to it, so
    /// anything after the image is slow to read.
    /// </summary>
    private static void MoveDataToTheEnd(MigrationBuilder migrationBuilder, string table, string ownerId, string owners)
    {
        var old = $"{table}Old";
        migrationBuilder.RenameTable(name: table, newName: old);

        migrationBuilder.CreateTable(
            name: table,
            columns: columns => new
            {
                OwnerId = columns.Column<int>(name: ownerId, type: "INTEGER", nullable: false),
                ContentType = columns.Column<string>(type: "TEXT", nullable: false),
                UpdatedAt = columns.Column<DateTime>(type: "TEXT", nullable: false),
                Thumbnail = columns.Column<byte[]>(type: "BLOB", nullable: true),
                Data = columns.Column<byte[]>(type: "BLOB", nullable: false)
            },
            constraints: constraints =>
            {
                constraints.PrimaryKey($"PK_{table}", x => x.OwnerId);
                constraints.ForeignKey(
                    name: $"FK_{table}_{owners}_{ownerId}",
                    column: x => x.OwnerId,
                    principalTable: owners,
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.Sql(
            $"""
            INSERT INTO {table} ({ownerId}, ContentType, UpdatedAt, Data)
            SELECT {ownerId}, ContentType, UpdatedAt, Data FROM {old};
            """);

        migrationBuilder.DropTable(name: old);
    }
}
