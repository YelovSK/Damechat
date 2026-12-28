using Damechat.Core.Avatars;
using Damechat.Core.Characters;
using Damechat.Core.Chats;
using Damechat.Core.Connections;
using Damechat.Core.Lore;
using Damechat.Core.Personas;
using Damechat.Core.Presets;
using Damechat.Core.Settings;
using Damechat.Core.Usage;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Damechat.Server.Data;

public sealed class DamechatDbContext(DbContextOptions<DamechatDbContext> options) : DbContext(options)
{
    public DbSet<Character> Characters => Set<Character>();
    public DbSet<CharacterAvatar> CharacterAvatars => Set<CharacterAvatar>();
    public DbSet<Persona> Personas => Set<Persona>();
    public DbSet<PersonaAvatar> PersonaAvatars => Set<PersonaAvatar>();
    public DbSet<Preset> Presets => Set<Preset>();
    public DbSet<Lorebook> Lorebooks => Set<Lorebook>();
    public DbSet<Connection> Connections => Set<Connection>();
    public DbSet<ModelProfile> ModelProfiles => Set<ModelProfile>();
    public DbSet<AppSettings> Settings => Set<AppSettings>();
    public DbSet<Chat> Chats => Set<Chat>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<Summary> Summaries => Set<Summary>();
    public DbSet<UsageRecord> UsageRecords => Set<UsageRecord>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configuration)
    {
        configuration.Properties<DateTime>().HaveConversion<UtcConverter>();
        configuration.Properties<MessageRole>().HaveConversion<string>();
        configuration.Properties<MessageStatus>().HaveConversion<string>();
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<CharacterAvatar>(avatar =>
        {
            avatar.HasKey(a => a.CharacterId);
            avatar.HasOne<Character>().WithOne(c => c.Avatar).HasForeignKey<CharacterAvatar>(a => a.CharacterId);
        });

        model.Entity<PersonaAvatar>(avatar =>
        {
            avatar.HasKey(a => a.PersonaId);
            avatar.HasOne<Persona>().WithOne(p => p.Avatar).HasForeignKey<PersonaAvatar>(a => a.PersonaId);
        });

        model.Entity<AppSettings>(settings =>
        {
            settings.Property(s => s.Id).ValueGeneratedNever();
            settings.HasOne(s => s.DefaultPreset).WithMany().OnDelete(DeleteBehavior.Restrict);
            settings.HasOne<ModelProfile>().WithMany().HasForeignKey(s => s.DefaultModelProfileId).OnDelete(DeleteBehavior.SetNull);
            settings.HasOne<ModelProfile>().WithMany().HasForeignKey(s => s.SummaryModelProfileId).OnDelete(DeleteBehavior.SetNull);
            settings.HasOne<Persona>().WithMany().HasForeignKey(s => s.DefaultPersonaId).OnDelete(DeleteBehavior.SetNull);
        });

        model.Entity<ModelProfile>()
            .HasOne(p => p.Connection).WithMany().OnDelete(DeleteBehavior.Restrict);

        model.Entity<Chat>(chat =>
        {
            chat.HasOne(c => c.Character).WithMany().OnDelete(DeleteBehavior.Restrict);
            chat.HasOne(c => c.Persona).WithMany().OnDelete(DeleteBehavior.SetNull);
            chat.HasOne(c => c.Preset).WithMany().OnDelete(DeleteBehavior.SetNull);
        });

        // NoAction where rows point into the message tree or at each other: SQLite then checks the keys once the
        // whole statement is done, so a set of messages can be deleted in one go. Cascading down the tree instead
        // would hit SQLite's recursion limit in long chats.
        model.Entity<Message>(message =>
        {
            message.HasOne(m => m.Parent).WithMany().HasForeignKey(m => m.ParentId).OnDelete(DeleteBehavior.NoAction);
            // Everything a MessageTree needs, so that loading one doesn't read the messages themselves.
            message.HasIndex(m => new { m.ChatId, m.ParentId, m.Role, m.Position });
            message.ComplexProperty(m => m.Generation, generation => generation.ToJson());
        });

        model.Entity<Branch>(branch =>
        {
            branch.HasOne(b => b.HeadMessage).WithMany().HasForeignKey(b => b.HeadMessageId).OnDelete(DeleteBehavior.NoAction);
            branch.HasOne(b => b.ParentBranch).WithMany().HasForeignKey(b => b.ParentBranchId).OnDelete(DeleteBehavior.NoAction);
        });

        model.Entity<Summary>()
            .HasOne(s => s.Message).WithOne().HasForeignKey<Summary>(s => s.MessageId);
    }

    /// <summary>SQLite has no time zones, so without this the API would return local-looking times.</summary>
    private sealed class UtcConverter() : ValueConverter<DateTime, DateTime>(
        value => value.ToUniversalTime(),
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
