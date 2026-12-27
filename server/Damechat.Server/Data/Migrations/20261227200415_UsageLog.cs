using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Damechat.Server.Data.Migrations;

/// <inheritdoc />
public partial class _20261227200415_UsageLog : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "UsageRecords",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                Model = table.Column<string>(type: "TEXT", nullable: false),
                PromptTokens = table.Column<int>(type: "INTEGER", nullable: false),
                CachedTokens = table.Column<int>(type: "INTEGER", nullable: true),
                CompletionTokens = table.Column<int>(type: "INTEGER", nullable: false),
                ReasoningTokens = table.Column<int>(type: "INTEGER", nullable: true),
                Cost = table.Column<double>(type: "REAL", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UsageRecords", x => x.Id);
            });

        // Replies from before the log existed.
        migrationBuilder.Sql(
            """
            INSERT INTO UsageRecords (CreatedAt, Model, PromptTokens, CachedTokens, CompletionTokens, ReasoningTokens, Cost)
            SELECT CreatedAt, Generation ->> 'Model', Generation ->> 'PromptTokens', Generation ->> 'CachedTokens',
                Generation ->> 'CompletionTokens', Generation ->> 'ReasoningTokens', Generation ->> 'Cost'
            FROM Messages
            WHERE Generation ->> 'PromptTokens' IS NOT NULL;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "UsageRecords");
    }
}
