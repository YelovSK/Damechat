using Damechat.Core.Connections;
using Damechat.Core.Results;
using Damechat.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace Damechat.Server.Features.Replies;

public sealed class ProfilePicker(DamechatDbContext db)
{
    /// <summary>The profiles in the given order, repeats included, or the default one if none are given.</summary>
    public async Task<Result<List<ModelProfile>>> FindAsync(List<int> ids)
    {
        if (ids.Count == 0)
        {
            if (await db.Settings.Select(s => s.DefaultModelProfileId).SingleAsync() is not { } defaultId)
                return Error.Invalid("Pick a model, or set a default one in the settings.");

            ids = [defaultId];
        }

        var found = await db.ModelProfiles.Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
        return ids.All(found.ContainsKey) ? ids.Select(id => found[id]).ToList() : Error.NotFound("Model profile");
    }
}
