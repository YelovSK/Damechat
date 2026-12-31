using System.Text.Json.Serialization;
using Damechat.Core.Prompts;
using Damechat.Server.Completions;
using Damechat.Server.Features.Characters;
using Damechat.Server.Features.Chats;
using Damechat.Server.Features.Connections;
using Damechat.Server.Features.Login;
using Damechat.Server.Features.Lorebooks;
using Damechat.Server.Features.Personas;
using Damechat.Server.Features.Presets;
using Damechat.Server.Features.Replies;
using Damechat.Server.Features.Settings;
using Damechat.Server.Features.SillyTavern;
using Damechat.Server.Features.Usage;

namespace Damechat.Server.Http;

/// <summary>
/// Everything endpoints take and return. The compiler doesn't notice when a type is missing here, its endpoint just fails.
/// </summary>
[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Metadata)]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(LoginInput))]
[JsonSerializable(typeof(LoginDto))]
[JsonSerializable(typeof(CharacterInput))]
[JsonSerializable(typeof(CharacterDto))]
[JsonSerializable(typeof(List<CharacterListItem>))]
[JsonSerializable(typeof(PersonaInput))]
[JsonSerializable(typeof(PersonaDto))]
[JsonSerializable(typeof(List<PersonaDto>))]
[JsonSerializable(typeof(PresetInput))]
[JsonSerializable(typeof(PresetDto))]
[JsonSerializable(typeof(List<PresetDto>))]
[JsonSerializable(typeof(LorebookInput))]
[JsonSerializable(typeof(LorebookDto))]
[JsonSerializable(typeof(List<LorebookListItem>))]
[JsonSerializable(typeof(ConnectionInput))]
[JsonSerializable(typeof(ConnectionDto))]
[JsonSerializable(typeof(List<ConnectionDto>))]
[JsonSerializable(typeof(List<ModelInfo>))]
[JsonSerializable(typeof(ModelProfileInput))]
[JsonSerializable(typeof(ModelProfileDto))]
[JsonSerializable(typeof(List<ModelProfileDto>))]
[JsonSerializable(typeof(SettingsDto))]
[JsonSerializable(typeof(StartChatInput))]
[JsonSerializable(typeof(ChatDto))]
[JsonSerializable(typeof(OpenedChatDto))]
[JsonSerializable(typeof(NewChatDto))]
[JsonSerializable(typeof(List<ChatListItem>))]
[JsonSerializable(typeof(SetPersonaInput))]
[JsonSerializable(typeof(SetPresetInput))]
[JsonSerializable(typeof(RenameInput))]
[JsonSerializable(typeof(CreateBranchInput))]
[JsonSerializable(typeof(SwipeInput))]
[JsonSerializable(typeof(BranchHistory))]
[JsonSerializable(typeof(EditInput))]
[JsonSerializable(typeof(List<MessageDto>))]
[JsonSerializable(typeof(SendInput))]
[JsonSerializable(typeof(ReplyInput))]
[JsonSerializable(typeof(StartedReplies))]
[JsonSerializable(typeof(ReplyEvent))]
[JsonSerializable(typeof(ImpersonationInput))]
[JsonSerializable(typeof(ImpersonationEvent))]
[JsonSerializable(typeof(Prompt))]
[JsonSerializable(typeof(ImportSummary))]
[JsonSerializable(typeof(List<DailyUsage>))]
internal sealed partial class ApiJson : JsonSerializerContext;
