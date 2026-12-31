using Microsoft.AspNetCore.Diagnostics;
using SQLite.Framework.Enums;
using SQLite.Framework.Exceptions;

namespace Damechat.Server.Http;

/// <summary>Lets the database be the one place that checks references, instead of querying for each before every write.</summary>
public sealed class ForeignKeyExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception.GetBaseException() is not SQLiteException { Result: SQLiteResult.Constraint, Message: "FOREIGN KEY constraint failed" })
            return false;

        await Results
            .Problem("Something still uses this, or it refers to something that no longer exists.", statusCode: StatusCodes.Status409Conflict)
            .ExecuteAsync(context);

        return true;
    }
}
