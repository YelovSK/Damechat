using System.ComponentModel.DataAnnotations;

namespace Damechat.Server.Features.Characters;

/// <param name="Description">Only the beginning.</param>
public sealed record CharacterListItem(int Id, string Name, string Description, string? ThumbnailUrl);

public sealed record CharacterDto(
    int Id,
    string Name,
    string Description,
    string Personality,
    string Scenario,
    string ExampleDialogue,
    string Instructions,
    string PostHistoryInstructions,
    string CreatorNotes,
    List<string> Greetings,
    List<int> LorebookIds,
    string? AvatarUrl);

public sealed record CharacterInput(
    [Required] string Name,
    List<string> Greetings,
    List<int> LorebookIds,
    string Description = "",
    string Personality = "",
    string Scenario = "",
    string ExampleDialogue = "",
    string Instructions = "",
    string PostHistoryInstructions = "",
    string CreatorNotes = "");
