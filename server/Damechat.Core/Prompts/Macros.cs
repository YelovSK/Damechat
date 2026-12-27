using System.Text.RegularExpressions;

namespace Damechat.Core.Prompts;

/// <summary>Fills in the placeholders that SillyTavern character cards use for names.</summary>
public sealed partial class Macros(string character, string? user)
{
    private const string UnnamedUser = "User";

    private readonly string _user = user ?? UnnamedUser;

    public string Expand(string text) => Placeholder().Replace(text, match =>
        match.ValueSpan.Contains("char", StringComparison.OrdinalIgnoreCase) ||
        match.ValueSpan.Contains("bot", StringComparison.OrdinalIgnoreCase)
            ? character
            : _user);

    [GeneratedRegex(@"\{\{(char|user)\}\}|<(bot|user)>", RegexOptions.IgnoreCase)]
    private static partial Regex Placeholder();
}
