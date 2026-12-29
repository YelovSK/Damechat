using System.ComponentModel.DataAnnotations;
using Damechat.Core.Chats;

namespace Damechat.Server.Features.Chats;

public sealed record ChatListItem(int Id, string? Title, ParticipantDto Character, List<BranchListItem> Branches, DateTime UpdatedAt);

/// <param name="ForkPosition">How many messages are shared with the parent branch.</param>
/// <param name="Preview">The beginning of the latest message.</param>
public sealed record BranchListItem(
    int Id,
    string? Name,
    int? ParentBranchId,
    int ForkPosition,
    int MessageCount,
    string Preview,
    DateTime UpdatedAt);

/// <param name="PresetId">Null for the default.</param>
/// <param name="Cost">What all replies in the chat cost together, as far as providers reported it.</param>
public sealed record ChatDto(
    int Id,
    string? Title,
    ParticipantDto Character,
    ParticipantDto? Persona,
    int? PresetId,
    double Cost,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    List<BranchDto> Branches);

/// <summary>Everything needed to show a chat.</summary>
public sealed record OpenedChatDto(ChatDto Chat, int BranchId, BranchHistory History);

public sealed record ParticipantDto(int Id, string Name, string? ThumbnailUrl);

/// <param name="ForkMessageId">The last message shared with the parent branch. Null if they differ from the start.</param>
/// <param name="ForkPosition">How many messages are shared with the parent branch.</param>
/// <param name="Preview">The beginning of the latest message.</param>
public sealed record BranchDto(
    int Id,
    string? Name,
    int? ParentBranchId,
    int? ForkMessageId,
    int ForkPosition,
    int? HeadMessageId,
    int MessageCount,
    string Preview,
    DateTime CreatedAt,
    DateTime UpdatedAt);

/// <param name="After">The message that the first one follows. Null if they start at the beginning.</param>
/// <param name="Summaries">Always all of them, because new ones attach to older messages.</param>
public sealed record BranchHistory(int? After, List<MessageDto> Messages, List<SummaryDto> Summaries);

/// <param name="Alternates">Ids of all replies to the same message, this one included.</param>
public sealed record MessageDto(
    int Id,
    MessageRole Role,
    string Content,
    MessageStatus Status,
    GenerationDto? Generation,
    List<int> Alternates,
    DateTime CreatedAt)
{
    public static MessageDto From(Message message, MessageTree tree) => new(
        message.Id,
        message.Role,
        message.Content,
        message.Status,
        message.Generation is null ? null : GenerationDto.From(message.Generation),
        tree.AlternatesOf(message.Id),
        message.CreatedAt);
}

/// <param name="HasReasoning">Reasoning is often longer than the reply and rarely read, so it's only sent when asked for.</param>
public sealed record GenerationDto(
    string ProfileName,
    string Model,
    bool HasReasoning,
    string? Error,
    string? FinishReason,
    string? Provider,
    int? PromptTokens,
    int? CachedTokens,
    int? CompletionTokens,
    int? ReasoningTokens,
    double? Cost,
    int? FirstTokenMs,
    int? TotalMs)
{
    public static GenerationDto From(GenerationInfo generation) => new(
        generation.ProfileName,
        generation.Model,
        generation.Reasoning is not null,
        generation.Error,
        generation.FinishReason,
        generation.Provider,
        generation.PromptTokens,
        generation.CachedTokens,
        generation.CompletionTokens,
        generation.ReasoningTokens,
        generation.Cost,
        generation.FirstTokenMs,
        generation.TotalMs);
}

/// <param name="MessageId">The last message the summary covers.</param>
public sealed record SummaryDto(int Id, int MessageId, string Content);

/// <summary>What a chat would begin with.</summary>
public sealed record NewChatDto(ParticipantDto Character, List<string> Greetings);

/// <param name="Greeting">The index of the greeting to answer. Ignored if the character has none.</param>
/// <param name="PresetId">Null for the default.</param>
/// <param name="ModelProfileIds">Empty for the default.</param>
public sealed record StartChatInput(
    int CharacterId,
    int Greeting,
    int? PersonaId,
    int? PresetId,
    [Required] string Content,
    List<int> ModelProfileIds);

public sealed record RenameInput([Required] string Name);

public sealed record SetPersonaInput(int? PersonaId);

public sealed record SetPresetInput(int? PresetId);

/// <param name="MessageId">The message to continue from.</param>
public sealed record CreateBranchInput(int ParentBranchId, int MessageId, string? Name = null);

public sealed record SwipeInput(int MessageId);

public sealed record EditInput([Required] string Content);
