using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Damechat.Core.Results;
using Damechat.Server.Http;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Damechat.Server.Features.Login;

public sealed record LoginInput([Required] string Password);

public sealed record LoginDto(bool IsRequired);

public static class LoginEndpoints
{
    /// <param name="password">Null to let everyone in.</param>
    public static void MapLogin(this IEndpointRouteBuilder api, string? password)
    {
        var login = api.MapGroup("/login").AllowAnonymous();
        login.MapGet("/", () => new LoginDto(password is not null));
        if (password is null)
            return;

        login.MapPost("/", async (LoginInput input, HttpContext context) =>
        {
            if (!IsSame(input.Password, password))
                return WrongPassword.ToHttp();

            var user = new ClaimsPrincipal(new ClaimsIdentity(CookieAuthenticationDefaults.AuthenticationScheme));
            await context.SignInAsync(user, new AuthenticationProperties { IsPersistent = true });
            return Results.NoContent();
        }).RequireRateLimiting(LoginSetup.AttemptLimit);

        login.MapDelete("/", async (HttpContext context) =>
        {
            await context.SignOutAsync();
            return Results.NoContent();
        });
    }

    private static Result WrongPassword => Error.Invalid("Wrong password.");

    // Takes the same time however much of the password is right.
    private static bool IsSame(string a, string b)
        => CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(a)), SHA256.HashData(Encoding.UTF8.GetBytes(b)));
}
