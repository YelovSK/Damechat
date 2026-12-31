using Damechat.Server.Data;
using Damechat.Tests.Api;
using Microsoft.Extensions.DependencyInjection;
using SQLite.Framework;
using SQLite.Framework.Extensions;

namespace Damechat.Tests.Data;

/// <summary>Fails when an entity changes without a migration, or with one that can't deal with existing rows.</summary>
public sealed class MigrationTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("damechat-").FullName;

    [Fact]
    public async Task NewDatabasesMatchTheEntities()
    {
        await using var server = new TestServer(_folder, _ => { });

        AssertMatchesEntities(server.Services.GetRequiredService<DamechatDatabase>());
    }

    [Fact]
    public async Task OldDatabasesAreUpgradedToMatchTheEntities()
    {
        var script = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Data", "EntityFramework.sql"));
        using (var old = new SQLiteDatabase(new SQLiteOptionsBuilder(Path.Combine(_folder, "damechat.db")).Build()))
            old.Execute(script);

        await using var server = new TestServer(_folder, _ => { });

        var db = server.Services.GetRequiredService<DamechatDatabase>();
        AssertMatchesEntities(db);
        Assert.Equal("Hi", (await db.Messages.SingleAsync()).Content);
        Assert.Equal(1, await db.Summaries.CountAsync());
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static void AssertMatchesEntities(DamechatDatabase db)
    {
        var entities = typeof(DamechatDatabase).GetProperties()
            .Where(property => property.PropertyType.IsGenericType && property.PropertyType.GetGenericTypeDefinition() == typeof(SQLiteTable<>))
            .Select(property => property.PropertyType.GenericTypeArguments[0])
            .ToList();

        Assert.NotEmpty(entities);
        var issues = entities.SelectMany(entity => db.Schema.ValidateModel(entity).Issues).ToList();
        Assert.True(issues.Count == 0, string.Join('\n', issues));
    }
}
