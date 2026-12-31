using Damechat.Core.Avatars;
using Damechat.Core.Characters;
using Damechat.Core.Chats;
using Damechat.Core.Connections;
using Damechat.Core.Lore;
using Damechat.Core.Personas;
using Damechat.Core.Presets;
using Damechat.Core.Settings;
using Damechat.Core.Usage;
using SQLite.Framework;
using SQLite.Framework.Enums;
using SQLite.Framework.Extensions;
using SQLite.Framework.Generated;

namespace Damechat.Server.Data;

public static class DatabaseSetup
{
    private const string OldHistoryTable = "__EFMigrationsHistory";
    private const string LastOldMigration = "20261230162924_ImpersonationInstructions";

    public static IServiceCollection AddDatabase(this IServiceCollection services, string path)
    {
        var avatars = Path.Combine(Path.GetDirectoryName(path)!, "avatars");
        services.AddSingleton(new AvatarFiles(avatars));

        var options = new SQLiteOptionsBuilder(path)
            .UseWalMode()
            .UseBlockReadsDuringTransaction()
            .UseEnumStorage(EnumStorageMode.Text)
            .UseDateTimeStorage(DateTimeStorageMode.TextFormatted, UtcConverter.Format)
            .UseDateOnlyStorage(DateOnlyStorageMode.Text)
            .AddTypeConverter<DateTime>(new UtcConverter())
            .AddTypeConverter<GenerationInfo>(new SQLiteJsonConverter<GenerationInfo>(DatabaseJson.Default.GenerationInfo))
            .AddTypeConverter<List<string>>(new SQLiteJsonConverter<List<string>>(DatabaseJson.Default.ListString))
            .UseGeneratedMaterializers()
            .DisableReflectionFallback()
            .Build();
        return services.AddSingleton(_ => new DamechatDatabase(options));
    }

    public static async Task InitializeDatabaseAsync(this IServiceProvider services)
    {
        var db = services.GetRequiredService<DamechatDatabase>();
        var path = db.Options.DatabasePath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var migrations = Migrations(db);
        if (File.Exists(path) && !(await migrations.PlanAsync()).IsUpToDate)
            await UpgradeAsync(db, migrations, path);
        else
            await migrations.MigrateAsync();

        if (!await db.Settings.AnyAsync())
        {
            await using var transaction = await db.BeginTransactionAsync();
            var preset = new Preset { Name = "Standard" };
            await db.Presets.AddAsync(preset);
            await db.Settings.AddAsync(new AppSettings { DefaultPresetId = preset.Id });
            await transaction.CommitAsync();
        }

        await FailInterruptedRepliesAsync(db);
    }

    /// <summary>A version that has been released must not change anymore. Every later change to an entity needs a new one.</summary>
    private static SQLiteMigrationRunner Migrations(DamechatDatabase db) => db.Schema.Migrations()
        // Databases from the time of Entity Framework have all of this already. Only what is missing gets created.
        .Version(1, step => step
            .CreateTable<Character>()
            .CreateTable<CharacterAvatar>()
            .CreateTable<Persona>()
            .CreateTable<PersonaAvatar>()
            .CreateTable<Preset>()
            .CreateTable<Lorebook>()
            .CreateTable<LoreEntry>()
            .CreateTable<CharacterLorebook>()
            .CreateTable<Connection>()
            .CreateTable<ModelProfile>()
            .CreateTable<AppSettings>()
            .CreateTable<Chat>()
            .CreateTable<Message>()
            .CreateTable<Branch>()
            .CreateTable<Summary>()
            .CreateTable<UsageRecord>());

    private static async Task UpgradeAsync(DamechatDatabase db, SQLiteMigrationRunner migrations, string path)
    {
        if (await db.Schema.TableExistsAsync(OldHistoryTable)
            && await db.ExecuteScalarAsync<string>($"SELECT MAX(MigrationId) FROM {OldHistoryTable}", []) != LastOldMigration)
        {
            throw new InvalidOperationException(
                "This database is too old to be upgraded directly. Start the last version of Damechat that used Entity Framework once, then this one.");
        }

        var backupPath = $"{path}.{DateTime.UtcNow:yyyyMMddHHmmss}.bak";
        await db.ExecuteAsync("VACUUM INTO @path", [new SQLiteParameter { Name = "@path", Value = backupPath }]);
        await migrations.MigrateAsync();

        // Migrations that move data leave its old place in the file empty.
        await db.ExecuteAsync("VACUUM", []);
        await db.ExecuteAsync("PRAGMA wal_checkpoint(TRUNCATE)", []);
    }

    private static async Task FailInterruptedRepliesAsync(DamechatDatabase db)
    {
        var interrupted = await db.Messages.Where(m => m.Status == MessageStatus.Generating).ToListAsync();
        foreach (var message in interrupted)
        {
            message.Status = MessageStatus.Failed;
            message.Generation?.Error = "The server went down while this reply was being written.";
        }

        await db.Messages.UpdateRangeAsync(interrupted);
    }
}
