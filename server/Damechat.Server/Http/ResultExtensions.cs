using Damechat.Core.Results;

namespace Damechat.Server.Http;

public static class ResultExtensions
{
    public static IResult ToHttp(this Result result) => result switch
    {
        Ok => Results.NoContent(),
        Error error => error.ToHttp(),
    };

    public static IResult ToHttp<T>(this Result<T> result) where T : notnull => result switch
    {
        T value => Results.Ok(value),
        Error error => error.ToHttp(),
    };

    public static async Task<IResult> ToHttp(this Task<Result> result) => (await result).ToHttp();

    public static async Task<IResult> ToHttp<T>(this Task<Result<T>> result) where T : notnull => (await result).ToHttp();

    public static async Task<IResult> ToHttp<T>(this Task<Result<T>> result, Func<T, IResult> toHttp) where T : notnull => await result switch
    {
        T value => toHttp(value),
        Error error => error.ToHttp(),
    };

    private static IResult ToHttp(this Error error) => Results.Problem(error.Message, statusCode: error.Kind switch
    {
        ErrorKind.NotFound => StatusCodes.Status404NotFound,
        ErrorKind.Invalid => StatusCodes.Status400BadRequest,
        ErrorKind.Conflict => StatusCodes.Status409Conflict,
        ErrorKind.Upstream => StatusCodes.Status502BadGateway,
        _ => throw new ArgumentOutOfRangeException(nameof(error), error.Kind, null),
    });
}
