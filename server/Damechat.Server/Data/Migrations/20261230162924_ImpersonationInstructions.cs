using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Damechat.Server.Data.Migrations;

/// <inheritdoc />
public partial class _20261230162924_ImpersonationInstructions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ImpersonationInstructions",
            table: "Presets",
            type: "TEXT",
            nullable: false,
            defaultValue: "");

        // Not as the column's default, because SQLite doesn't take one with line breaks once there are rows.
        migrationBuilder.Sql(
            """
            UPDATE Presets SET ImpersonationInstructions =
            'This time, write as {{user}} instead of {{char}}, even if you were told not to before.
            Write {{user}}''s next message, in the voice, perspective and length of their earlier ones.
            Never write {{char}}''s words, thoughts or actions. Reply with the message only.';
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "ImpersonationInstructions",
            table: "Presets");
    }
}
