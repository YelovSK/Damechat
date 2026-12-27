using Damechat.Core.Avatars;
using Damechat.Core.Chats;
using Damechat.Core.Settings;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Damechat.Server.Data;

public static class DatabaseSetup
{
    public static IServiceCollection AddDatabase(this IServiceCollection services, string path)
    {
        var connectionString = new SqliteConnectionStringBuilder { DataSource = path }.ToString();
        return services.AddDbContext<DamechatDbContext>(options => options.UseSqlite(connectionString));
    }

    public static async Task InitializeDatabaseAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DamechatDbContext>();

        var path = Path.GetFullPath(new SqliteConnectionStringBuilder(db.Database.GetConnectionString()).DataSource);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        if (File.Exists(path) && (await db.Database.GetPendingMigrationsAsync()).Any())
            await UpgradeAsync(db, path);
        else
            await db.Database.MigrateAsync();

        if (!await db.Settings.AnyAsync())
        {
            db.Settings.Add(new AppSettings());
            await db.SaveChangesAsync();
        }

        await FailInterruptedRepliesAsync(db);
    }

    private static async Task UpgradeAsync(DamechatDbContext db, string path)
    {
        var backupPath = $"{path}.{DateTime.UtcNow:yyyyMMddHHmmss}.bak";
        await db.Database.ExecuteSqlAsync($"VACUUM INTO {backupPath}");
        await db.Database.MigrateAsync();
        await RecreateThumbnailsAsync(db, db.CharacterAvatars);
        await RecreateThumbnailsAsync(db, db.PersonaAvatars);

        // Migrations that move data leave its old place in the file empty.
        await db.Database.ExecuteSqlAsync($"VACUUM");
        await db.Database.ExecuteSqlAsync($"PRAGMA wal_checkpoint(TRUNCATE)");
    }

    /// <summary>Migrations can't make images. They clear the thumbnails that have to be made again.</summary>
    private static async Task RecreateThumbnailsAsync<T>(DamechatDbContext db, IQueryable<T> avatars) where T : Avatar
    {
        await foreach (var avatar in avatars.Where(a => a.Thumbnail == null).AsAsyncEnumerable())
        {
            avatar.RecreateThumbnail();
            await db.SaveChangesAsync();

            // Lets go of the original, which can be large.
            db.ChangeTracker.Clear();
        }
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
