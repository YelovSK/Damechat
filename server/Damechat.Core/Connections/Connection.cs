namespace Damechat.Core.Connections;

/// <summary>An OpenAI-compatible API.</summary>
public sealed class Connection
{
    public int Id { get; init; }
    public required string Name { get; set; }

    /// <summary>Everything before "/chat/completions", such as https://openrouter.ai/api/v1.</summary>
    public required string BaseUrl { get; set; }

    public string ApiKey { get; set; } = "";
}
