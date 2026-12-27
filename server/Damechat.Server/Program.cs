using System.Text.Json;
using System.Text.Json.Serialization;
using Damechat.Server.Completions;
using Damechat.Server.Data;
using Damechat.Server.Features.Characters;
using Damechat.Server.Features.Chats;
using Damechat.Server.Features.Connections;
using Damechat.Server.Features.Lorebooks;
using Damechat.Server.Features.Personas;
using Damechat.Server.Features.Presets;
using Damechat.Server.Features.Replies;
using Damechat.Server.Features.Settings;
using Damechat.Server.Features.SillyTavern;
using Damechat.Server.Features.Summaries;
using Damechat.Server.Features.Usage;
using Damechat.Server.Http;

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;

services.AddDatabase(builder.Configuration["DatabasePath"] ?? "damechat.db");

services.AddProblemDetails();
services.AddExceptionHandler<ForeignKeyExceptionHandler>();
services.AddValidation();
services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
    options.SerializerOptions.RespectNullableAnnotations = true;
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
});

// The timeout covers the wait for the first byte, which slow local models can take minutes for. Streams may run longer.
services.AddHttpClient<ICompletionClient, OpenAiClient>(client => client.Timeout = TimeSpan.FromMinutes(5));

services.AddScoped<MeteredCompletions>();

services.AddScoped<CharacterService>();
services.AddScoped<ChatService>();
services.AddScoped<SillyTavernImporter>();
services.AddScoped<BranchService>();
services.AddScoped<MessageService>();

services.AddScoped<ReplyService>();
services.AddScoped<ReplyWriter>();
services.AddScoped<ConversationReader>();
services.AddSingleton<ReplyStream>();
services.AddSingleton<ReplyRunner>();
services.AddHostedService(provider => provider.GetRequiredService<ReplyRunner>());

services.AddSingleton<SummaryQueue>();
services.AddHostedService<SummaryWorker>();

var app = builder.Build();

await app.Services.InitializeDatabaseAsync();

app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();

var api = app.MapGroup("/api");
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

app.MapFallbackToFile("index.html");

app.Run();
