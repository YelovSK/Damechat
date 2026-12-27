using System.ComponentModel.DataAnnotations;

namespace Damechat.Server.Features.Characters;

public sealed record CharacterListItem(int Id, string Name, bool HasAvatar, DateTime UpdatedAt);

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
    bool HasAvatar,
    DateTime UpdatedAt);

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
