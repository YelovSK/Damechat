using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Damechat.Server.Data.Migrations;

/// <inheritdoc />
public partial class _20261227194113_Presets : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Presets",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", nullable: false),
                Instructions = table.Column<string>(type: "TEXT", nullable: false),
                PostHistoryInstructions = table.Column<string>(type: "TEXT", nullable: false),
                SummaryInstructions = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Presets", x => x.Id);
            });

        migrationBuilder.Sql(
            """
            INSERT INTO Presets (Id, Name, Instructions, PostHistoryInstructions, SummaryInstructions)
            SELECT 1, 'Default', Instructions, PostHistoryInstructions, SummaryInstructions FROM Settings;
            """);

        migrationBuilder.DropColumn(
            name: "Instructions",
            table: "Settings");

        migrationBuilder.DropColumn(
            name: "PostHistoryInstructions",
            table: "Settings");

        migrationBuilder.DropColumn(
            name: "SummaryInstructions",
            table: "Settings");

        migrationBuilder.AddColumn<int>(
            name: "DefaultPresetId",
            table: "Settings",
            type: "INTEGER",
            nullable: false,
            defaultValue: 1);

        migrationBuilder.AddColumn<int>(
            name: "PresetId",
            table: "Chats",
            type: "INTEGER",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Settings_DefaultPresetId",
            table: "Settings",
            column: "DefaultPresetId");

        migrationBuilder.CreateIndex(
            name: "IX_Chats_PresetId",
            table: "Chats",
            column: "PresetId");

        migrationBuilder.AddForeignKey(
            name: "FK_Chats_Presets_PresetId",
            table: "Chats",
            column: "PresetId",
            principalTable: "Presets",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);

        migrationBuilder.AddForeignKey(
            name: "FK_Settings_Presets_DefaultPresetId",
            table: "Settings",
            column: "DefaultPresetId",
            principalTable: "Presets",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Instructions",
            table: "Settings",
            type: "TEXT",
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "PostHistoryInstructions",
            table: "Settings",
            type: "TEXT",
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "SummaryInstructions",
            table: "Settings",
            type: "TEXT",
            nullable: false,
            defaultValue: "");

        migrationBuilder.Sql(
            """
            UPDATE Settings SET (Instructions, PostHistoryInstructions, SummaryInstructions) =
                (SELECT Instructions, PostHistoryInstructions, SummaryInstructions FROM Presets WHERE Id = DefaultPresetId);
            """);

        migrationBuilder.DropForeignKey(
            name: "FK_Chats_Presets_PresetId",
            table: "Chats");

        migrationBuilder.DropForeignKey(
            name: "FK_Settings_Presets_DefaultPresetId",
            table: "Settings");

        migrationBuilder.DropTable(
            name: "Presets");

        migrationBuilder.DropIndex(
            name: "IX_Settings_DefaultPresetId",
            table: "Settings");

        migrationBuilder.DropIndex(
            name: "IX_Chats_PresetId",
            table: "Chats");

        migrationBuilder.DropColumn(
            name: "DefaultPresetId",
            table: "Settings");

        migrationBuilder.DropColumn(
            name: "PresetId",
            table: "Chats");
    }
}
