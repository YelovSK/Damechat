using System.ComponentModel.DataAnnotations;
using Damechat.Core.Chats;

namespace Damechat.Server.Features.Chats;

public sealed record ChatListItem(int Id, string? Title, int CharacterId, string CharacterName, int BranchCount, DateTime UpdatedAt);

/// <param name="Cost">What all replies in the chat cost together, as far as providers reported it.</param>
public sealed record ChatDto(
    int Id,
    string? Title,
    ParticipantDto Character,
    ParticipantDto? Persona,
    double Cost,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    List<BranchDto> Branches);

public sealed record ParticipantDto(int Id, string Name, string? AvatarUrl);

/// <param name="ForkMessageId">The last message shared with the parent branch. Null if they differ from the start.</param>
/// <param name="ForkPosition">How many messages are shared with the parent branch.</param>
public sealed record BranchDto(
    int Id,
    string? Name,
    int? ParentBranchId,
    int? ForkMessageId,
    int ForkPosition,
    int? HeadMessageId,
    int MessageCount,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record BranchHistory(List<MessageDto> Messages, List<SummaryDto> Summaries);

/// <param name="Alternates">Ids of all replies to the same message, this one included.</param>
public sealed record MessageDto(
    int Id,
    MessageRole Role,
    string Content,
    MessageStatus Status,
    GenerationInfo? Generation,
    List<int> Alternates,
    DateTime CreatedAt);

/// <param name="MessageId">The last message the summary covers.</param>
public sealed record SummaryDto(int Id, int MessageId, string Content);

public sealed record CreateChatInput(int CharacterId, int? PersonaId = null);

public sealed record RenameInput([Required] string Name);

public sealed record SetPersonaInput(int? PersonaId);

/// <param name="MessageId">The message to continue from.</param>
public sealed record CreateBranchInput(int ParentBranchId, int MessageId, string? Name = null);

public sealed record SwipeInput(int MessageId);

public sealed record EditInput([Required] string Content);
