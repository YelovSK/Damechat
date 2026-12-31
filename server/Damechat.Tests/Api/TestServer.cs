using Damechat.Server.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Damechat.Tests.Api;

/// <summary>The real server, with its data in the given folder. The folder can be deleted once this is disposed.</summary>
public sealed class TestServer(string folder, Action<IWebHostBuilder> configure) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder host)
    {
        host.UseSetting("DatabasePath", Path.Combine(folder, "damechat.db"));
        configure(host);
    }

    public override async ValueTask DisposeAsync()
    {
        // The server disposes its services as well once it is told to stop, and this wouldn't wait for it to be done.
        Services.GetRequiredService<DamechatDatabase>().Dispose();
        await base.DisposeAsync();
    }
}
