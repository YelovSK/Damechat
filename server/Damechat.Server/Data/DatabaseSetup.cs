using Damechat.Core.Avatars;
using Damechat.Core.Chats;
using Damechat.Core.Presets;
using Damechat.Core.Settings;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Damechat.Server.Data;

public static class DatabaseSetup
{
    public static IServiceCollection AddDatabase(this IServiceCollection services, string path)
    {
        var avatars = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, "avatars");
        services.AddSingleton(new AvatarFiles(avatars));

        var connectionString = new SqliteConnectionStringBuilder { DataSource = path }.ToString();
        return services.AddDbContext<DamechatDbContext>(options => options.UseSqlite(connectionString));
    }

    public static async Task InitializeDatabaseAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DamechatDbContext>();

        var path = Path.GetFullPath(new SqliteConnectionStringBuilder(db.Database.GetConnectionString()).DataSource);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        AddMigrationFunctions(db, scope.ServiceProvider.GetRequiredService<AvatarFiles>());
        if (File.Exists(path) && (await db.Database.GetPendingMigrationsAsync()).Any())
            await UpgradeAsync(db, path);
        else
            await db.Database.MigrateAsync();

        if (!await db.Settings.AnyAsync())
        {
            db.Settings.Add(new AppSettings { DefaultPreset = new Preset { Name = "Standard" } });
            await db.SaveChangesAsync();
        }

        await FailInterruptedRepliesAsync(db);
    }

    /// <summary>What the AvatarFiles migration needs to move images out of the database.</summary>
    private static void AddMigrationFunctions(DamechatDbContext db, AvatarFiles files)
    {
        var connection = (SqliteConnection)db.Database.GetDbConnection();
        connection.CreateFunction("write_avatar", (byte[] image) => files.Write(image, AvatarImage.DetectFormat(image)));
        connection.CreateFunction("create_thumbnail", (byte[] image) => AvatarImage.CreateThumbnail(image, AvatarImage.DetectFormat(image)));
    }

    private static async Task UpgradeAsync(DamechatDbContext db, string path)
    {
        var backupPath = $"{path}.{DateTime.UtcNow:yyyyMMddHHmmss}.bak";
        await db.Database.ExecuteSqlAsync($"VACUUM INTO {backupPath}");
        await db.Database.MigrateAsync();

        // Migrations that move data leave its old place in the file empty.
        await db.Database.ExecuteSqlAsync($"VACUUM");
        await db.Database.ExecuteSqlAsync($"PRAGMA wal_checkpoint(TRUNCATE)");
    }

    private static async Task FailInterruptedRepliesAsync(DamechatDbContext db)
    {
        var interrupted = await db.Messages.Where(m => m.Status == MessageStatus.Generating).ToListAsync();
        foreach (var message in interrupted)
        {
            message.Status = MessageStatus.Failed;
            message.Generation?.Error = "The server went down while this reply was being written.";
        }

        await db.SaveChangesAsync();
    }
}
