using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Damechat.Server.Data.Migrations;

/// <inheritdoc />
public partial class _20261228135012_MessageTreeIndex : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Messages_ChatId",
            table: "Messages");

        migrationBuilder.CreateIndex(
            name: "IX_Messages_ChatId_ParentId_Role_Position",
            table: "Messages",
            columns: new[] { "ChatId", "ParentId", "Role", "Position" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Messages_ChatId_ParentId_Role_Position",
            table: "Messages");

        migrationBuilder.CreateIndex(
            name: "IX_Messages_ChatId",
            table: "Messages",
            column: "ChatId");
    }
}
