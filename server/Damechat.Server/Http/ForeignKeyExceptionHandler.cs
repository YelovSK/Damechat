using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.Sqlite;

namespace Damechat.Server.Http;

/// <summary>Lets the database be the one place that checks references, instead of querying for each before every write.</summary>
public sealed class ForeignKeyExceptionHandler : IExceptionHandler
{
    private const int ForeignKeyViolation = 787;

    // What a RESTRICT foreign key raises.
    private const int TriggerViolation = 1811;

    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception.GetBaseException() is not SqliteException { SqliteExtendedErrorCode: ForeignKeyViolation or TriggerViolation })
            return false;

        await Results
            .Problem("Something still uses this, or it refers to something that no longer exists.", statusCode: StatusCodes.Status409Conflict)
            .ExecuteAsync(context);

        return true;
    }
}
