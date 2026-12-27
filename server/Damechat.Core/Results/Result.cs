using System.Diagnostics.CodeAnalysis;

namespace Damechat.Core.Results;

public enum ErrorKind
{
    NotFound,
    Invalid,
    Conflict,
    Upstream,
}

public readonly record struct Error(ErrorKind Kind, string Message)
{
    public static Error NotFound(string what) => new(ErrorKind.NotFound, $"{what} not found.");
    public static Error Invalid(string message) => new(ErrorKind.Invalid, message);
    public static Error Conflict(string message) => new(ErrorKind.Conflict, message);
    public static Error Upstream(string message) => new(ErrorKind.Upstream, message);
}

public readonly record struct Ok;

public union Result(Ok, Error);

public union Result<T>(T, Error) where T : notnull
{
    public bool IsSuccess([MaybeNullWhen(false)] out T value, out Error error)
    {
        if (Value is T success)
        {
            value = success;
            error = default;
            return true;
        }

        value = default;
        error = (Error)Value!;
        return false;
    }
}
