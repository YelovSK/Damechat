using Damechat.Core.Characters;
using Damechat.Core.Lore;
using Damechat.Core.Personas;
using Damechat.Core.Presets;
using Damechat.Core.Prompts;
using Damechat.Core.Settings;

namespace Damechat.Tests.Prompts;

public class PromptBuilderTests
{
    private static readonly PromptInput Input = new()
    {
        Settings = new AppSettings(),
        Preset = new Preset { Name = "Test", Instructions = "Play {{char}} for {{user}}." },
        Character = new Character { Name = "Mira", Description = "A smuggler." },
        Persona = new Persona { Name = "Tom", Description = "A cop." },
        History = [new(PromptRole.Assistant, "Lost, officer?"), new(PromptRole.User, "Where is the Rusty Anchor?")],
        TokenBudget = 10_000,
    };

    [Fact]
    public void PutsBlocksInOneSystemMessageBeforeTheHistory()
    {
        var prompt = PromptBuilder.Build(Input);

        Assert.Equal(["Instructions", "Character", "Persona"], prompt.Blocks.Select(b => b.Name));
        Assert.Equal("Play Mira for Tom.\n\n# Mira\nA smuggler.\n\n# Tom\nA cop.", prompt.Messages[0].Content);
        Assert.Equal(Input.History, prompt.Messages.Skip(1));
    }

    [Fact]
    public void CharacterInstructionsReplaceThePresetsOnesAndCanEmbedThem()
    {
        var character = new Character { Name = "Mira", Instructions = "Be brief. {{original}}" };

        var prompt = PromptBuilder.Build(Input with { Character = character });

        Assert.Equal("Be brief. Play Mira for Tom.", prompt.Blocks[0].Content);
    }

    [Fact]
    public void PostHistoryInstructionsComeLast()
    {
        var preset = new Preset { Name = "Test", PostHistoryInstructions = "Stay in character." };

        var prompt = PromptBuilder.Build(Input with { Preset = preset });

        Assert.Equal(new PromptMessage(PromptRole.System, "Stay in character."), prompt.Messages[^1]);
    }

    [Fact]
    public void ImpersonatingOnlyChangesWhatComesAfterTheHistory()
    {
        var input = Input with
        {
            Preset = new Preset { Name = "Test", PostHistoryInstructions = "Stay in character.", ImpersonationInstructions = "Write as {{user}}." },
        };

        var prompt = PromptBuilder.BuildImpersonation(input, "Be rude to {{char}}.");

        Assert.Equal(PromptBuilder.Build(input).Messages.SkipLast(1), prompt.Messages.SkipLast(1));
        Assert.Equal("Write as Tom.\n\n# Directions for this message\nBe rude to Mira.", prompt.Messages[^1].Content);
        Assert.Equal("Write as Tom.", PromptBuilder.BuildImpersonation(input, "").Messages[^1].Content);
    }

    [Fact]
    public void IncludesSummaryAndMentionedLore()
    {
        var prompt = PromptBuilder.Build(Input with
        {
            Summary = "They met at the docks.",
            Lore =
            [
                new LoreEntry { Content = "A bar.", Keys = ["rusty anchor"] },
                new LoreEntry { Content = "A dragon.", Keys = ["dragon"] },
            ],
        });

        Assert.Contains("They met at the docks.", prompt.Messages[0].Content);
        Assert.Contains("A bar.", prompt.Messages[0].Content);
        Assert.DoesNotContain("A dragon.", prompt.Messages[0].Content);
    }

    [Fact]
    public void DropsTheOldestMessagesWhenOverBudget()
    {
        var history = Enumerable.Range(0, 10).Select(i => new PromptMessage(PromptRole.User, $"{i}" + new string('x', 399))).ToList();

        var prompt = PromptBuilder.Build(Input with { History = history, TokenBudget = 400 });

        Assert.Equal(history.TakeLast(10 - prompt.DroppedMessages), prompt.Messages.Skip(1));
        Assert.InRange(prompt.DroppedMessages, 1, 9);
        Assert.InRange(prompt.Tokens, 1, 400);
    }

    [Fact]
    public void KeepsTheNewestMessageEvenWhenNothingFits()
    {
        var prompt = PromptBuilder.Build(Input with { TokenBudget = 0 });

        Assert.Equal(Input.History[^1], prompt.Messages[^1]);
        Assert.Equal(1, prompt.DroppedMessages);
    }
}
