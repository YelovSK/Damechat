using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Damechat.Server.Data.Migrations;

/// <inheritdoc />
public partial class _20261227193506_AvatarFiles : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        MoveImagesToFiles(migrationBuilder, "CharacterAvatars", "CharacterId", "Characters");
        MoveImagesToFiles(migrationBuilder, "PersonaAvatars", "PersonaId", "Personas");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
        => throw new NotSupportedException("The images are files now. Restore the backup from before the upgrade instead.");

    private static void MoveImagesToFiles(MigrationBuilder migrationBuilder, string table, string ownerId, string owners)
    {
        var old = $"{table}Old";
        migrationBuilder.RenameTable(name: table, newName: old);

        migrationBuilder.CreateTable(
            name: table,
            columns: columns => new
            {
                OwnerId = columns.Column<int>(name: ownerId, type: "INTEGER", nullable: false),
                FileName = columns.Column<string>(type: "TEXT", nullable: false),
                Thumbnail = columns.Column<byte[]>(type: "BLOB", nullable: false)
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

        // The two functions come from DatabaseSetup. A damaged image keeps its file, but gets an empty thumbnail.
        migrationBuilder.Sql(
            $"""
            INSERT INTO {table} ({ownerId}, FileName, Thumbnail)
            SELECT {ownerId}, write_avatar(Data), ifnull(create_thumbnail(Data), x'') FROM {old};
            """);

        migrationBuilder.DropTable(name: old);
    }
}
