using Damechat.Core.Lore;
using Damechat.Server.Data;
using SQLite.Framework.Extensions;

namespace Damechat.Server.Features.Lorebooks;

public static class LorebookQueries
{
    public static async Task AddLorebookAsync(this DamechatDatabase db, Lorebook lorebook)
    {
        await using var transaction = await db.BeginTransactionAsync();
        await db.Lorebooks.AddAsync(lorebook);
        await db.AddEntriesAsync(lorebook);
        await transaction.CommitAsync();
    }

    /// <summary>Returns false if there is no such lorebook.</summary>
    public static async Task<bool> ReplaceLorebookAsync(this DamechatDatabase db, Lorebook lorebook)
    {
        await using var transaction = await db.BeginTransactionAsync();
        if (await db.Lorebooks.UpdateAsync(lorebook) == 0)
            return false;

        await db.LoreEntries.Where(e => e.LorebookId == lorebook.Id).ExecuteDeleteAsync();
        await db.AddEntriesAsync(lorebook);
        await transaction.CommitAsync();
        return true;
    }

    private static Task AddEntriesAsync(this DamechatDatabase db, Lorebook lorebook)
    {
        foreach (var entry in lorebook.Entries)
            entry.LorebookId = lorebook.Id;

        return db.LoreEntries.AddRangeAsync(lorebook.Entries);
    }
}
