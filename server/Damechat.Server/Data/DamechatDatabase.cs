using Damechat.Core.Avatars;
using Damechat.Core.Characters;
using Damechat.Core.Chats;
using Damechat.Core.Connections;
using Damechat.Core.Lore;
using Damechat.Core.Personas;
using Damechat.Core.Presets;
using Damechat.Core.Settings;
using Damechat.Core.Usage;
using Microsoft.Extensions.Validation;
using SQLite.Framework;
using SQLite.Framework.Enums;

namespace Damechat.Server.Data;

// Endpoints take it as a parameter, which validation would otherwise mistake for input.
[SkipValidation]
public sealed class DamechatDatabase(SQLiteOptions options) : SQLiteDatabase(options)
{
    public SQLiteTable<Character> Characters => Table<Character>();
    public SQLiteTable<CharacterAvatar> CharacterAvatars => Table<CharacterAvatar>();
    public SQLiteTable<CharacterLorebook> CharacterLorebooks => Table<CharacterLorebook>();
    public SQLiteTable<Persona> Personas => Table<Persona>();
    public SQLiteTable<PersonaAvatar> PersonaAvatars => Table<PersonaAvatar>();
    public SQLiteTable<Preset> Presets => Table<Preset>();
    public SQLiteTable<Lorebook> Lorebooks => Table<Lorebook>();
    public SQLiteTable<LoreEntry> LoreEntries => Table<LoreEntry>();
    public SQLiteTable<Connection> Connections => Table<Connection>();
    public SQLiteTable<ModelProfile> ModelProfiles => Table<ModelProfile>();
    public SQLiteTable<AppSettings> Settings => Table<AppSettings>();
    public SQLiteTable<Chat> Chats => Table<Chat>();
    public SQLiteTable<Branch> Branches => Table<Branch>();
    public SQLiteTable<Message> Messages => Table<Message>();
    public SQLiteTable<Summary> Summaries => Table<Summary>();
    public SQLiteTable<UsageRecord> UsageRecords => Table<UsageRecord>();

    protected override void OnModelCreating(SQLiteModelBuilder model)
    {
        model.Entity<Character>()
            .ToTable("Characters")
            .HasKey(c => c.Id)
            .AutoIncrement(c => c.Id);

        model.Entity<CharacterAvatar>()
            .ToTable("CharacterAvatars")
            .HasKey(a => a.CharacterId)
            .ForeignKey<Character>(a => a.CharacterId, SQLiteForeignKeyAction.Cascade);

        model.Entity<CharacterLorebook>()
            .HasColumnName(l => l.CharacterId, "CharactersId")
            .HasColumnName(l => l.LorebookId, "LorebooksId")
            .HasKey(l => new { l.CharacterId, l.LorebookId })
            .ForeignKey<Character>(l => l.CharacterId, SQLiteForeignKeyAction.Cascade)
            .ForeignKey<Lorebook>(l => l.LorebookId, SQLiteForeignKeyAction.Cascade)
            .Index(l => l.LorebookId, "IX_CharacterLorebook_LorebooksId");

        model.Entity<Persona>()
            .ToTable("Personas")
            .HasKey(p => p.Id)
            .AutoIncrement(p => p.Id);

        model.Entity<PersonaAvatar>()
            .ToTable("PersonaAvatars")
            .HasKey(a => a.PersonaId)
            .ForeignKey<Persona>(a => a.PersonaId, SQLiteForeignKeyAction.Cascade);

        model.Entity<Preset>()
            .ToTable("Presets")
            .HasKey(p => p.Id)
            .AutoIncrement(p => p.Id);

        model.Entity<Lorebook>()
            .ToTable("Lorebooks")
            .HasKey(b => b.Id)
            .AutoIncrement(b => b.Id);

        model.Entity<LoreEntry>()
            .HasKey(e => e.Id)
            .AutoIncrement(e => e.Id)
            .ForeignKey<Lorebook>(e => e.LorebookId, SQLiteForeignKeyAction.Cascade)
            .Index(e => e.LorebookId, "IX_LoreEntry_LorebookId");

        model.Entity<Connection>()
            .ToTable("Connections")
            .HasKey(c => c.Id)
            .AutoIncrement(c => c.Id);

        model.Entity<ModelProfile>()
            .ToTable("ModelProfiles")
            .HasKey(p => p.Id)
            .AutoIncrement(p => p.Id)
            .ForeignKey<Connection>(p => p.ConnectionId, SQLiteForeignKeyAction.Restrict)
            .Index(p => p.ConnectionId, "IX_ModelProfiles_ConnectionId");

        model.Entity<AppSettings>()
            .ToTable("Settings")
            .HasKey(s => s.Id)
            .ForeignKey<Preset>(s => s.DefaultPresetId, SQLiteForeignKeyAction.Restrict)
            .ForeignKey<ModelProfile>(s => s.DefaultModelProfileId, SQLiteForeignKeyAction.SetNull)
            .ForeignKey<ModelProfile>(s => s.SummaryModelProfileId, SQLiteForeignKeyAction.SetNull)
            .ForeignKey<Persona>(s => s.DefaultPersonaId, SQLiteForeignKeyAction.SetNull)
            .Index(s => s.DefaultPresetId, "IX_Settings_DefaultPresetId")
            .Index(s => s.DefaultModelProfileId, "IX_Settings_DefaultModelProfileId")
            .Index(s => s.SummaryModelProfileId, "IX_Settings_SummaryModelProfileId")
            .Index(s => s.DefaultPersonaId, "IX_Settings_DefaultPersonaId");

        model.Entity<Chat>()
            .ToTable("Chats")
            .HasKey(c => c.Id)
            .AutoIncrement(c => c.Id)
            .ForeignKey<Character>(c => c.CharacterId, SQLiteForeignKeyAction.Restrict)
            .ForeignKey<Persona>(c => c.PersonaId, SQLiteForeignKeyAction.SetNull)
            .ForeignKey<Preset>(c => c.PresetId, SQLiteForeignKeyAction.SetNull)
            .Index(c => c.CharacterId, "IX_Chats_CharacterId")
            .Index(c => c.PersonaId, "IX_Chats_PersonaId")
            .Index(c => c.PresetId, "IX_Chats_PresetId");

        // NoAction where rows point into the message tree or at each other: SQLite then checks the keys once the
        // whole statement is done, so a set of messages can be deleted in one go. Cascading down the tree instead
        // would hit SQLite's recursion limit in long chats.
        model.Entity<Message>()
            .ToTable("Messages")
            .HasKey(m => m.Id)
            .AutoIncrement(m => m.Id)
            .ForeignKey<Chat>(m => m.ChatId, SQLiteForeignKeyAction.Cascade)
            .ForeignKey<Message>(m => m.ParentId, SQLiteForeignKeyAction.NoAction)
            .Index(m => m.ParentId, "IX_Messages_ParentId")
            // Everything a MessageTree needs, so that loading one doesn't read the messages themselves.
            .Index(m => new { m.ChatId, m.ParentId, m.Role, m.Position }, "IX_Messages_ChatId_ParentId_Role_Position");

        model.Entity<Branch>()
            .ToTable("Branches")
            .HasKey(b => b.Id)
            .AutoIncrement(b => b.Id)
            .ForeignKey<Chat>(b => b.ChatId, SQLiteForeignKeyAction.Cascade)
            .ForeignKey<Message>(b => b.HeadMessageId, SQLiteForeignKeyAction.NoAction)
            .ForeignKey<Branch>(b => b.ParentBranchId, SQLiteForeignKeyAction.NoAction)
            .Index(b => b.ChatId, "IX_Branches_ChatId")
            .Index(b => b.HeadMessageId, "IX_Branches_HeadMessageId")
            .Index(b => b.ParentBranchId, "IX_Branches_ParentBranchId");

        model.Entity<Summary>()
            .ToTable("Summaries")
            .HasKey(s => s.Id)
            .AutoIncrement(s => s.Id)
            .ForeignKey<Message>(s => s.MessageId, SQLiteForeignKeyAction.Cascade)
            .Index(s => s.MessageId, "IX_Summaries_MessageId", unique: true);

        model.Entity<UsageRecord>()
            .ToTable("UsageRecords")
            .HasKey(u => u.Id)
            .AutoIncrement(u => u.Id);
    }
}
