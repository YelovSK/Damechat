using System.Text.Json;

namespace Damechat.Core.Json;

/// <summary>Reads files made by all kinds of other programs, where a field of the wrong type counts as missing.</summary>
internal static class LooseJson
{
    extension(JsonElement parent)
    {
        public string Text(string name) => parent.Find(name, JsonValueKind.String)?.GetString() ?? "";

        public bool Flag(string name, bool fallback = false)
            => (parent.Find(name, JsonValueKind.True) ?? parent.Find(name, JsonValueKind.False))?.GetBoolean() ?? fallback;

        public int? Number(string name)
            => parent.Find(name, JsonValueKind.Number) is { } value && value.TryGetInt32(out var number) ? number : null;

        public long? LongNumber(string name)
            => parent.Find(name, JsonValueKind.Number) is { } value && value.TryGetInt64(out var number) ? number : null;

        public JsonElement? Object(string name) => parent.Find(name, JsonValueKind.Object);

        public IEnumerable<JsonElement> Items(string name)
            => parent.Find(name, JsonValueKind.Array) is { } array ? array.EnumerateArray() : [];

        public IEnumerable<string> Texts(string name)
            => parent.Items(name).Where(item => item.ValueKind == JsonValueKind.String).Select(item => item.GetString()!);

        private JsonElement? Find(string name, JsonValueKind kind)
            => parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(name, out var value) && value.ValueKind == kind ? value : null;
    }
}
