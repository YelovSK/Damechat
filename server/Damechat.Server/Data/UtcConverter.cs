using System.Globalization;
using SQLite.Framework;
using SQLite.Framework.Enums;

namespace Damechat.Server.Data;

/// <summary>SQLite has no time zones, so without this the API would return local-looking times.</summary>
internal sealed class UtcConverter : ISQLiteTypeConverter
{
    public const string Format = "yyyy-MM-dd HH:mm:ss.FFFFFFF";

    public SQLiteColumnType ColumnType => SQLiteColumnType.Text;

    public object? ToDatabase(object? value)
        => value is DateTime time ? time.ToUniversalTime().ToString(Format, CultureInfo.InvariantCulture) : null;

    public object? FromDatabase(object? value)
        => value is string text ? DateTime.SpecifyKind(DateTime.ParseExact(text, Format, CultureInfo.InvariantCulture), DateTimeKind.Utc) : null;
}
