using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Damechat.Server.Data.Migrations;

/// <inheritdoc />
public partial class _20261227163015_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Characters",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", nullable: false),
                Description = table.Column<string>(type: "TEXT", nullable: false),
                Personality = table.Column<string>(type: "TEXT", nullable: false),
                Scenario = table.Column<string>(type: "TEXT", nullable: false),
                ExampleDialogue = table.Column<string>(type: "TEXT", nullable: false),
                Instructions = table.Column<string>(type: "TEXT", nullable: false),
                PostHistoryInstructions = table.Column<string>(type: "TEXT", nullable: false),
                Greetings = table.Column<string>(type: "TEXT", nullable: false),
                CreatorNotes = table.Column<string>(type: "TEXT", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Characters", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Connections",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", nullable: false),
                BaseUrl = table.Column<string>(type: "TEXT", nullable: false),
                ApiKey = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Connections", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Lorebooks",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Lorebooks", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Personas",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", nullable: false),
                Description = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Personas", x => x.Id);
            });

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

        migrationBuilder.CreateTable(
            name: "ModelProfiles",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", nullable: false),
                ConnectionId = table.Column<int>(type: "INTEGER", nullable: false),
                Model = table.Column<string>(type: "TEXT", nullable: false),
                ContextTokens = table.Column<int>(type: "INTEGER", nullable: false),
                MaxOutputTokens = table.Column<int>(type: "INTEGER", nullable: true),
                Temperature = table.Column<double>(type: "REAL", nullable: true),
                TopP = table.Column<double>(type: "REAL", nullable: true),
                ExtraBody = table.Column<string>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ModelProfiles", x => x.Id);
                table.ForeignKey(
                    name: "FK_ModelProfiles_Connections_ConnectionId",
                    column: x => x.ConnectionId,
                    principalTable: "Connections",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "CharacterLorebook",
            columns: table => new
            {
                CharactersId = table.Column<int>(type: "INTEGER", nullable: false),
                LorebooksId = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CharacterLorebook", x => new { x.CharactersId, x.LorebooksId });
                table.ForeignKey(
                    name: "FK_CharacterLorebook_Characters_CharactersId",
                    column: x => x.CharactersId,
                    principalTable: "Characters",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_CharacterLorebook_Lorebooks_LorebooksId",
                    column: x => x.LorebooksId,
                    principalTable: "Lorebooks",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "LoreEntry",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                LorebookId = table.Column<int>(type: "INTEGER", nullable: false),
                Title = table.Column<string>(type: "TEXT", nullable: false),
                Content = table.Column<string>(type: "TEXT", nullable: false),
                Keys = table.Column<string>(type: "TEXT", nullable: false),
                IsConstant = table.Column<bool>(type: "INTEGER", nullable: false),
                IsEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                SortOrder = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LoreEntry", x => x.Id);
                table.ForeignKey(
                    name: "FK_LoreEntry_Lorebooks_LorebookId",
                    column: x => x.LorebookId,
                    principalTable: "Lorebooks",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Chats",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                CharacterId = table.Column<int>(type: "INTEGER", nullable: false),
                PersonaId = table.Column<int>(type: "INTEGER", nullable: true),
                Title = table.Column<string>(type: "TEXT", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Chats", x => x.Id);
                table.ForeignKey(
                    name: "FK_Chats_Characters_CharacterId",
                    column: x => x.CharacterId,
                    principalTable: "Characters",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Chats_Personas_PersonaId",
                    column: x => x.PersonaId,
                    principalTable: "Personas",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateTable(
            name: "Settings",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false),
                Instructions = table.Column<string>(type: "TEXT", nullable: false),
                PostHistoryInstructions = table.Column<string>(type: "TEXT", nullable: false),
                SummaryInstructions = table.Column<string>(type: "TEXT", nullable: false),
                LoreScanMessages = table.Column<int>(type: "INTEGER", nullable: false),
                SummaryThresholdTokens = table.Column<int>(type: "INTEGER", nullable: true),
                DefaultModelProfileId = table.Column<int>(type: "INTEGER", nullable: true),
                SummaryModelProfileId = table.Column<int>(type: "INTEGER", nullable: true),
                DefaultPersonaId = table.Column<int>(type: "INTEGER", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Settings", x => x.Id);
                table.ForeignKey(
                    name: "FK_Settings_ModelProfiles_DefaultModelProfileId",
                    column: x => x.DefaultModelProfileId,
                    principalTable: "ModelProfiles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_Settings_ModelProfiles_SummaryModelProfileId",
                    column: x => x.SummaryModelProfileId,
                    principalTable: "ModelProfiles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_Settings_Personas_DefaultPersonaId",
                    column: x => x.DefaultPersonaId,
                    principalTable: "Personas",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateTable(
            name: "Messages",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                ChatId = table.Column<int>(type: "INTEGER", nullable: false),
                ParentId = table.Column<int>(type: "INTEGER", nullable: true),
                Role = table.Column<string>(type: "TEXT", nullable: false),
                Content = table.Column<string>(type: "TEXT", nullable: false),
                Status = table.Column<string>(type: "TEXT", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                Generation = table.Column<string>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Messages", x => x.Id);
                table.ForeignKey(
                    name: "FK_Messages_Chats_ChatId",
                    column: x => x.ChatId,
                    principalTable: "Chats",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Messages_Messages_ParentId",
                    column: x => x.ParentId,
                    principalTable: "Messages",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "Branches",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                ChatId = table.Column<int>(type: "INTEGER", nullable: false),
                Name = table.Column<string>(type: "TEXT", nullable: true),
                HeadMessageId = table.Column<int>(type: "INTEGER", nullable: true),
                ParentBranchId = table.Column<int>(type: "INTEGER", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Branches", x => x.Id);
                table.ForeignKey(
                    name: "FK_Branches_Branches_ParentBranchId",
                    column: x => x.ParentBranchId,
                    principalTable: "Branches",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Branches_Chats_ChatId",
                    column: x => x.ChatId,
                    principalTable: "Chats",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Branches_Messages_HeadMessageId",
                    column: x => x.HeadMessageId,
                    principalTable: "Messages",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "Summaries",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                MessageId = table.Column<int>(type: "INTEGER", nullable: false),
                Content = table.Column<string>(type: "TEXT", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Summaries", x => x.Id);
                table.ForeignKey(
                    name: "FK_Summaries_Messages_MessageId",
                    column: x => x.MessageId,
                    principalTable: "Messages",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Branches_ChatId",
            table: "Branches",
            column: "ChatId");

        migrationBuilder.CreateIndex(
            name: "IX_Branches_HeadMessageId",
            table: "Branches",
            column: "HeadMessageId");

        migrationBuilder.CreateIndex(
            name: "IX_Branches_ParentBranchId",
            table: "Branches",
            column: "ParentBranchId");

        migrationBuilder.CreateIndex(
            name: "IX_CharacterLorebook_LorebooksId",
            table: "CharacterLorebook",
            column: "LorebooksId");

        migrationBuilder.CreateIndex(
            name: "IX_Chats_CharacterId",
            table: "Chats",
            column: "CharacterId");

        migrationBuilder.CreateIndex(
            name: "IX_Chats_PersonaId",
            table: "Chats",
            column: "PersonaId");

        migrationBuilder.CreateIndex(
            name: "IX_LoreEntry_LorebookId",
            table: "LoreEntry",
            column: "LorebookId");

        migrationBuilder.CreateIndex(
            name: "IX_Messages_ChatId",
            table: "Messages",
            column: "ChatId");

        migrationBuilder.CreateIndex(
            name: "IX_Messages_ParentId",
            table: "Messages",
            column: "ParentId");

        migrationBuilder.CreateIndex(
            name: "IX_ModelProfiles_ConnectionId",
            table: "ModelProfiles",
            column: "ConnectionId");

        migrationBuilder.CreateIndex(
            name: "IX_Settings_DefaultModelProfileId",
            table: "Settings",
            column: "DefaultModelProfileId");

        migrationBuilder.CreateIndex(
            name: "IX_Settings_DefaultPersonaId",
            table: "Settings",
            column: "DefaultPersonaId");

        migrationBuilder.CreateIndex(
            name: "IX_Settings_SummaryModelProfileId",
            table: "Settings",
            column: "SummaryModelProfileId");

        migrationBuilder.CreateIndex(
            name: "IX_Summaries_MessageId",
            table: "Summaries",
            column: "MessageId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Avatars");

        migrationBuilder.DropTable(
            name: "Branches");

        migrationBuilder.DropTable(
            name: "CharacterLorebook");

        migrationBuilder.DropTable(
            name: "LoreEntry");

        migrationBuilder.DropTable(
            name: "Settings");

        migrationBuilder.DropTable(
            name: "Summaries");

        migrationBuilder.DropTable(
            name: "Lorebooks");

        migrationBuilder.DropTable(
            name: "ModelProfiles");

        migrationBuilder.DropTable(
            name: "Messages");

        migrationBuilder.DropTable(
            name: "Connections");

        migrationBuilder.DropTable(
            name: "Chats");

        migrationBuilder.DropTable(
            name: "Characters");

        migrationBuilder.DropTable(
            name: "Personas");
    }
}
