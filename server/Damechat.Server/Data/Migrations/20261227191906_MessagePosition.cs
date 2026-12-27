using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Damechat.Server.Data.Migrations;

/// <inheritdoc />
public partial class _20261227191906_MessagePosition : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "Position",
            table: "Messages",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.Sql(
            """
            WITH RECURSIVE Tree (Id, Position) AS (
                SELECT Id, 1 FROM Messages WHERE ParentId IS NULL
                UNION ALL
                SELECT m.Id, t.Position + 1 FROM Messages m JOIN Tree t ON m.ParentId = t.Id
            )
            UPDATE Messages SET Position = Tree.Position FROM Tree WHERE Messages.Id = Tree.Id;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Position",
            table: "Messages");
    }
}
