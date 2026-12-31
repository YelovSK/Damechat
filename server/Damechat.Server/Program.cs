using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;
using Damechat.Core.Chats;
using Damechat.Core.Prompts;
using Damechat.Server.Completions;
using Damechat.Server.Data;
using Damechat.Server.Features.Characters;
using Damechat.Server.Features.Chats;
using Damechat.Server.Features.Connections;
using Damechat.Server.Features.Login;
using Damechat.Server.Features.Lorebooks;
using Damechat.Server.Features.Personas;
using Damechat.Server.Features.Presets;
using Damechat.Server.Features.Replies;
using Damechat.Server.Features.Settings;
using Damechat.Server.Features.SillyTavern;
using Damechat.Server.Features.Summaries;
using Damechat.Server.Features.Usage;
using Damechat.Server.Http;
using Microsoft.AspNetCore.ResponseCompression;

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;

// Docker secrets
builder.Configuration.AddKeyPerFile("/run/secrets", optional: true);

var databasePath = Path.GetFullPath(builder.Configuration["DatabasePath"] ?? "damechat.db");
services.AddDatabase(databasePath);

// Editors like to end files with a line break, and secrets are files.
var password = builder.Configuration["Password"]?.TrimEnd('\r', '\n');
if (password is not null)
    services.AddLogin(password, Path.Combine(Path.GetDirectoryName(databasePath)!, "keys"));

services.AddProblemDetails();
services.AddExceptionHandler<ForeignKeyExceptionHandler>();
services.AddValidation();
services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.TypeInfoResolverChain.Add(ApiJson.Default);
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<MessageRole>(JsonNamingPolicy.CamelCase));
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<MessageStatus>(JsonNamingPolicy.CamelCase));
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter<PromptRole>(JsonNamingPolicy.CamelCase));
    options.SerializerOptions.RespectNullableAnnotations = true;
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
});

// The timeout covers the wait for the first byte, which slow local models can take minutes for, and then for each next part of a stream.
services.AddHttpClient<ICompletionClient, OpenAiClient>(client => client.Timeout = TimeSpan.FromMinutes(5));

services.AddScoped<MeteredCompletions>();

services.AddScoped<CharacterService>();
services.AddScoped<ChatService>();
services.AddScoped<SillyTavernImporter>();
services.AddScoped<BranchService>();
services.AddScoped<MessageService>();

services.AddScoped<ReplyService>();
services.AddScoped<ReplyWriter>();
services.AddScoped<Impersonator>();
services.AddScoped<ProfilePicker>();
services.AddScoped<ConversationReader>();
services.AddSingleton<ReplyStream>();
services.AddSingleton<ReplyRunner>();
services.AddHostedService(provider => provider.GetRequiredService<ReplyRunner>());

services.AddSingleton<SummaryQueue>();
services.AddHostedService<SummaryWorker>();

// Doesn't touch reply streams, which would arrive in larger pieces.
services.AddResponseCompression(options => options.EnableForHttps = true);
services.Configure<BrotliCompressionProviderOptions>(options => options.Level = CompressionLevel.Optimal);
services.Configure<GzipCompressionProviderOptions>(options => options.Level = CompressionLevel.Optimal);

var app = builder.Build();

await app.Services.InitializeDatabaseAsync();

app.UseExceptionHandler();
app.UseResponseCompression();
if (password is not null)
    app.UseRateLimiter();

var api = app.MapGroup("/api");
if (password is not null)
    api.RequireAuthorization();

api.MapLogin(password);
api.MapCharacters();
api.MapPersonas();
api.MapPresets();
api.MapLorebooks();
api.MapConnections();
api.MapModelProfiles();
api.MapSettings();
api.MapChats();
api.MapReplies();
api.MapSillyTavern();
api.MapUsage();
api.MapFallback(() => Results.Problem("No such endpoint.", statusCode: StatusCodes.Status404NotFound));

app.MapClient();

app.Run();
