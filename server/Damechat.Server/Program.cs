using Damechat.Server.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDatabase(builder.Configuration["DatabasePath"] ?? "damechat.db");

var app = builder.Build();

await app.Services.InitializeDatabaseAsync();

app.Run();
