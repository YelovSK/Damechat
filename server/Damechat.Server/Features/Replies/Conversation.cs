using Damechat.Core.Characters;
using Damechat.Core.Connections;
using Damechat.Core.Lore;
using Damechat.Core.Personas;
using Damechat.Core.Presets;
using Damechat.Core.Prompts;
using Damechat.Core.Settings;

namespace Damechat.Server.Features.Replies;

/// <summary>Everything that matters for what comes after a given message.</summary>
/// <param name="Summary">Covers all messages before <paramref name="History"/>.</param>
public sealed record Conversation(
    AppSettings Settings,
    Preset Preset,
    Character Character,
    Persona? Persona,
    IReadOnlyList<LoreEntry> Lore,
    string? Summary,
    IReadOnlyList<ConversationMessage> History)
{
    public IReadOnlyList<PromptMessage> PromptHistory => [.. History.Select(message => message.Prompt)];

    public Prompt BuildPrompt(ModelProfile profile) => PromptBuilder.Build(InputFor(profile));

    public Prompt BuildImpersonationPrompt(ModelProfile profile, string directions)
        => PromptBuilder.BuildImpersonation(InputFor(profile), directions);

    private PromptInput InputFor(ModelProfile profile) => new()
    {
        Settings = Settings,
        Preset = Preset,
        Character = Character,
        Persona = Persona,
        Lore = Lore,
        Summary = Summary,
        History = PromptHistory,
        TokenBudget = profile.PromptTokenBudget,
    };
}

public sealed record ConversationMessage(int Id, PromptMessage Prompt);
