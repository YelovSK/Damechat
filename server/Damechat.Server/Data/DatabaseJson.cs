using System.Text.Json.Serialization;
using Damechat.Core.Chats;

namespace Damechat.Server.Data;

/// <summary>What is stored as JSON inside a column.</summary>
[JsonSerializable(typeof(GenerationInfo))]
[JsonSerializable(typeof(List<string>))]
internal sealed partial class DatabaseJson : JsonSerializerContext;
