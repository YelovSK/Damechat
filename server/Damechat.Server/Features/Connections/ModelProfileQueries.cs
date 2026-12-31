using Damechat.Core.Connections;
using Damechat.Server.Data;
using SQLite.Framework.Extensions;

namespace Damechat.Server.Features.Connections;

public static class ModelProfileQueries
{
    /// <summary>The profile with its connection, ready to be called.</summary>
    public static async Task<ModelProfile> LoadProfileAsync(this DamechatDatabase db, int id, CancellationToken ct)
    {
        var profile = await db.ModelProfiles.SingleAsync(p => p.Id == id, ct);
        profile.Connection = await db.Connections.SingleAsync(c => c.Id == profile.ConnectionId, ct);
        return profile;
    }
}
