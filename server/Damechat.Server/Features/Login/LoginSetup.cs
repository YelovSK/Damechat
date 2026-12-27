using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.RateLimiting;

namespace Damechat.Server.Features.Login;

public static class LoginSetup
{
    public const string AttemptLimit = "login";

    private static readonly TimeSpan Duration = TimeSpan.FromDays(90);

    /// <summary>Keeps the login in a cookie, encrypted with keys from <paramref name="keyFolder"/>.</summary>
    public static void AddLogin(this IServiceCollection services, string password, string keyFolder)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("The password is empty. Set one, or remove the setting to run without a login.");

        services.AddAuthorization();
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
        {
            options.Cookie.Name = "damechat";
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.ExpireTimeSpan = Duration;
            options.Events.OnCheckSlidingExpiration = context =>
            {
                context.ShouldRenew = context.ElapsedTime > TimeSpan.FromDays(1);
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
        });

        // Cookies can only be read under the name they were made with, so a new password logs everyone out.
        services.AddDataProtection()
            .PersistKeysToFileSystem(new DirectoryInfo(keyFolder))
            .SetApplicationName(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(password))));

        services.AddRateLimiter(options =>
        {
            // For everyone together, because behind a proxy they all have the same address.
            options.AddFixedWindowLimiter(AttemptLimit, limit =>
            {
                limit.PermitLimit = 10;
                limit.Window = TimeSpan.FromMinutes(1);
            });
            options.OnRejected = (context, _) => new ValueTask(Results
                .Problem("Too many attempts. Try again in a minute.", statusCode: StatusCodes.Status429TooManyRequests)
                .ExecuteAsync(context.HttpContext));
        });
    }
}
