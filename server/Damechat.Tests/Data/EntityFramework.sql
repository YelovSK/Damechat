-- What the last version with Entity Framework left behind, with a row in every table. Has to stay as it is.
CREATE TABLE __EFMigrationsHistory (
    MigrationId TEXT NOT NULL CONSTRAINT PK___EFMigrationsHistory PRIMARY KEY,
    ProductVersion TEXT NOT NULL
);
CREATE TABLE Characters (
    Id INTEGER NOT NULL CONSTRAINT PK_Characters PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL,
    Personality TEXT NOT NULL,
    Scenario TEXT NOT NULL,
    ExampleDialogue TEXT NOT NULL,
    Instructions TEXT NOT NULL,
    PostHistoryInstructions TEXT NOT NULL,
    Greetings TEXT NOT NULL,
    CreatorNotes TEXT NOT NULL,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT NOT NULL
, SillyTavernFile TEXT NULL);
CREATE TABLE Connections (
    Id INTEGER NOT NULL CONSTRAINT PK_Connections PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    BaseUrl TEXT NOT NULL,
    ApiKey TEXT NOT NULL
);
CREATE TABLE Lorebooks (
    Id INTEGER NOT NULL CONSTRAINT PK_Lorebooks PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL
);
CREATE TABLE Personas (
    Id INTEGER NOT NULL CONSTRAINT PK_Personas PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    Description TEXT NOT NULL
);
CREATE TABLE ModelProfiles (
    Id INTEGER NOT NULL CONSTRAINT PK_ModelProfiles PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    ConnectionId INTEGER NOT NULL,
    Model TEXT NOT NULL,
    ContextTokens INTEGER NOT NULL,
    MaxOutputTokens INTEGER NULL,
    Temperature REAL NULL,
    TopP REAL NULL,
    ExtraBody TEXT NULL,
    CONSTRAINT FK_ModelProfiles_Connections_ConnectionId FOREIGN KEY (ConnectionId) REFERENCES Connections (Id) ON DELETE RESTRICT
);
CREATE TABLE CharacterLorebook (
    CharactersId INTEGER NOT NULL,
    LorebooksId INTEGER NOT NULL,
    CONSTRAINT PK_CharacterLorebook PRIMARY KEY (CharactersId, LorebooksId),
    CONSTRAINT FK_CharacterLorebook_Characters_CharactersId FOREIGN KEY (CharactersId) REFERENCES Characters (Id) ON DELETE CASCADE,
    CONSTRAINT FK_CharacterLorebook_Lorebooks_LorebooksId FOREIGN KEY (LorebooksId) REFERENCES Lorebooks (Id) ON DELETE CASCADE
);
CREATE TABLE LoreEntry (
    Id INTEGER NOT NULL CONSTRAINT PK_LoreEntry PRIMARY KEY AUTOINCREMENT,
    LorebookId INTEGER NOT NULL,
    Title TEXT NOT NULL,
    Content TEXT NOT NULL,
    Keys TEXT NOT NULL,
    IsConstant INTEGER NOT NULL,
    IsEnabled INTEGER NOT NULL,
    SortOrder INTEGER NOT NULL,
    CONSTRAINT FK_LoreEntry_Lorebooks_LorebookId FOREIGN KEY (LorebookId) REFERENCES Lorebooks (Id) ON DELETE CASCADE
);
CREATE TABLE Messages (
    Id INTEGER NOT NULL CONSTRAINT PK_Messages PRIMARY KEY AUTOINCREMENT,
    ChatId INTEGER NOT NULL,
    ParentId INTEGER NULL,
    Role TEXT NOT NULL,
    Content TEXT NOT NULL,
    Status TEXT NOT NULL,
    CreatedAt TEXT NOT NULL,
    Generation TEXT NULL, Position INTEGER NOT NULL DEFAULT 0,
    CONSTRAINT FK_Messages_Chats_ChatId FOREIGN KEY (ChatId) REFERENCES Chats (Id) ON DELETE CASCADE,
    CONSTRAINT FK_Messages_Messages_ParentId FOREIGN KEY (ParentId) REFERENCES Messages (Id)
);
CREATE TABLE Branches (
    Id INTEGER NOT NULL CONSTRAINT PK_Branches PRIMARY KEY AUTOINCREMENT,
    ChatId INTEGER NOT NULL,
    Name TEXT NULL,
    HeadMessageId INTEGER NULL,
    ParentBranchId INTEGER NULL,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT NOT NULL,
    CONSTRAINT FK_Branches_Branches_ParentBranchId FOREIGN KEY (ParentBranchId) REFERENCES Branches (Id),
    CONSTRAINT FK_Branches_Chats_ChatId FOREIGN KEY (ChatId) REFERENCES Chats (Id) ON DELETE CASCADE,
    CONSTRAINT FK_Branches_Messages_HeadMessageId FOREIGN KEY (HeadMessageId) REFERENCES Messages (Id)
);
CREATE TABLE Summaries (
    Id INTEGER NOT NULL CONSTRAINT PK_Summaries PRIMARY KEY AUTOINCREMENT,
    MessageId INTEGER NOT NULL,
    Content TEXT NOT NULL,
    CreatedAt TEXT NOT NULL,
    CONSTRAINT FK_Summaries_Messages_MessageId FOREIGN KEY (MessageId) REFERENCES Messages (Id) ON DELETE CASCADE
);
CREATE INDEX IX_Branches_ChatId ON Branches (ChatId);
CREATE INDEX IX_Branches_HeadMessageId ON Branches (HeadMessageId);
CREATE INDEX IX_Branches_ParentBranchId ON Branches (ParentBranchId);
CREATE INDEX IX_CharacterLorebook_LorebooksId ON CharacterLorebook (LorebooksId);
CREATE INDEX IX_LoreEntry_LorebookId ON LoreEntry (LorebookId);
CREATE INDEX IX_Messages_ParentId ON Messages (ParentId);
CREATE INDEX IX_ModelProfiles_ConnectionId ON ModelProfiles (ConnectionId);
CREATE UNIQUE INDEX IX_Summaries_MessageId ON Summaries (MessageId);
CREATE TABLE CharacterAvatars (
    CharacterId INTEGER NOT NULL CONSTRAINT PK_CharacterAvatars PRIMARY KEY,
    FileName TEXT NOT NULL,
    Thumbnail BLOB NOT NULL,
    CONSTRAINT FK_CharacterAvatars_Characters_CharacterId FOREIGN KEY (CharacterId) REFERENCES Characters (Id) ON DELETE CASCADE
);
CREATE TABLE PersonaAvatars (
    PersonaId INTEGER NOT NULL CONSTRAINT PK_PersonaAvatars PRIMARY KEY,
    FileName TEXT NOT NULL,
    Thumbnail BLOB NOT NULL,
    CONSTRAINT FK_PersonaAvatars_Personas_PersonaId FOREIGN KEY (PersonaId) REFERENCES Personas (Id) ON DELETE CASCADE
);
CREATE TABLE Presets (
    Id INTEGER NOT NULL CONSTRAINT PK_Presets PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    Instructions TEXT NOT NULL,
    PostHistoryInstructions TEXT NOT NULL,
    SummaryInstructions TEXT NOT NULL
, ImpersonationInstructions TEXT NOT NULL DEFAULT '');
CREATE TABLE Settings (
    Id INTEGER NOT NULL CONSTRAINT PK_Settings PRIMARY KEY,
    DefaultModelProfileId INTEGER NULL,
    DefaultPersonaId INTEGER NULL,
    DefaultPresetId INTEGER NOT NULL,
    LoreScanMessages INTEGER NOT NULL,
    SummaryModelProfileId INTEGER NULL,
    SummaryThresholdTokens INTEGER NULL,
    CONSTRAINT FK_Settings_ModelProfiles_DefaultModelProfileId FOREIGN KEY (DefaultModelProfileId) REFERENCES ModelProfiles (Id) ON DELETE SET NULL,
    CONSTRAINT FK_Settings_ModelProfiles_SummaryModelProfileId FOREIGN KEY (SummaryModelProfileId) REFERENCES ModelProfiles (Id) ON DELETE SET NULL,
    CONSTRAINT FK_Settings_Personas_DefaultPersonaId FOREIGN KEY (DefaultPersonaId) REFERENCES Personas (Id) ON DELETE SET NULL,
    CONSTRAINT FK_Settings_Presets_DefaultPresetId FOREIGN KEY (DefaultPresetId) REFERENCES Presets (Id) ON DELETE RESTRICT
);
CREATE TABLE Chats (
    Id INTEGER NOT NULL CONSTRAINT PK_Chats PRIMARY KEY AUTOINCREMENT,
    CharacterId INTEGER NOT NULL,
    CreatedAt TEXT NOT NULL,
    PersonaId INTEGER NULL,
    PresetId INTEGER NULL,
    Title TEXT NULL,
    UpdatedAt TEXT NOT NULL,
    CONSTRAINT FK_Chats_Characters_CharacterId FOREIGN KEY (CharacterId) REFERENCES Characters (Id) ON DELETE RESTRICT,
    CONSTRAINT FK_Chats_Personas_PersonaId FOREIGN KEY (PersonaId) REFERENCES Personas (Id) ON DELETE SET NULL,
    CONSTRAINT FK_Chats_Presets_PresetId FOREIGN KEY (PresetId) REFERENCES Presets (Id) ON DELETE SET NULL
);
CREATE INDEX IX_Settings_DefaultModelProfileId ON Settings (DefaultModelProfileId);
CREATE INDEX IX_Settings_DefaultPersonaId ON Settings (DefaultPersonaId);
CREATE INDEX IX_Settings_DefaultPresetId ON Settings (DefaultPresetId);
CREATE INDEX IX_Settings_SummaryModelProfileId ON Settings (SummaryModelProfileId);
CREATE INDEX IX_Chats_CharacterId ON Chats (CharacterId);
CREATE INDEX IX_Chats_PersonaId ON Chats (PersonaId);
CREATE INDEX IX_Chats_PresetId ON Chats (PresetId);
CREATE TABLE UsageRecords (
    Id INTEGER NOT NULL CONSTRAINT PK_UsageRecords PRIMARY KEY AUTOINCREMENT,
    CreatedAt TEXT NOT NULL,
    Model TEXT NOT NULL,
    PromptTokens INTEGER NOT NULL,
    CachedTokens INTEGER NULL,
    CompletionTokens INTEGER NOT NULL,
    ReasoningTokens INTEGER NULL,
    Cost REAL NULL
);
CREATE INDEX IX_Messages_ChatId_ParentId_Role_Position ON Messages (ChatId, ParentId, Role, Position);

INSERT INTO __EFMigrationsHistory VALUES ('20261230162924_ImpersonationInstructions', '11.0.1');
INSERT INTO Characters (Id, Name, Description, Personality, Scenario, ExampleDialogue, Instructions, PostHistoryInstructions, Greetings, CreatorNotes, CreatedAt, UpdatedAt)
VALUES (1, 'Mira', '', '', '', '', '', '', '["Hi"]', '', '2026-12-01 10:00:00', '2026-12-01 10:00:00');
INSERT INTO CharacterAvatars VALUES (1, 'mira.png', x'00');
INSERT INTO Personas VALUES (1, 'Tom', '');
INSERT INTO PersonaAvatars VALUES (1, 'tom.png', x'00');
INSERT INTO Presets (Id, Name, Instructions, PostHistoryInstructions, SummaryInstructions) VALUES (1, 'Standard', '', '', '');
INSERT INTO Lorebooks VALUES (1, 'Harbor');
INSERT INTO LoreEntry VALUES (1, 1, 'Watch', 'Searches ships.', '["patrol"]', 0, 1, 0);
INSERT INTO CharacterLorebook VALUES (1, 1);
INSERT INTO Connections VALUES (1, 'Local', 'http://localhost/v1', '');
INSERT INTO ModelProfiles VALUES (1, 'Small', 1, 'a/b', 32000, NULL, NULL, NULL, NULL);
INSERT INTO Settings VALUES (1, 1, 1, 1, 4, NULL, NULL);
INSERT INTO Chats VALUES (1, 1, '2026-12-01 10:00:00', 1, 1, 'Docks', '2026-12-01 10:00:00');
INSERT INTO Messages VALUES (1, 1, NULL, 'Assistant', 'Hi', 'Complete', '2026-12-01 10:00:00', NULL, 1);
INSERT INTO Branches VALUES (1, 1, 'Main', 1, NULL, '2026-12-01 10:00:00', '2026-12-01 10:00:00');
INSERT INTO Summaries VALUES (1, 1, 'A greeting.', '2026-12-01 10:00:00');
INSERT INTO UsageRecords VALUES (1, '2026-12-01 10:00:00', 'a/b', 1, NULL, 1, NULL, NULL);
