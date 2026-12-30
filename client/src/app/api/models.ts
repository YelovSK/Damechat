export interface CharacterListItem {
  id: number;
  name: string;
  /** Only the beginning. */
  description: string;
  thumbnailUrl: string | null;
}

export interface CharacterInput {
  name: string;
  description: string;
  personality: string;
  scenario: string;
  exampleDialogue: string;
  instructions: string;
  postHistoryInstructions: string;
  creatorNotes: string;
  greetings: string[];
  lorebookIds: number[];
}

export interface Character extends CharacterInput {
  id: number;
  avatarUrl: string | null;
}

export interface PersonaInput {
  name: string;
  description: string;
}

export interface Persona extends PersonaInput {
  id: number;
  thumbnailUrl: string | null;
  /** Used for new chats. */
  isDefault: boolean;
}

export interface LorebookListItem {
  id: number;
  name: string;
  entryCount: number;
}

export interface LoreEntry {
  title: string;
  content: string;
  keys: string[];
  isConstant: boolean;
  isEnabled: boolean;
}

export interface LorebookInput {
  name: string;
  entries: LoreEntry[];
}

export interface Lorebook extends LorebookInput {
  id: number;
}

export interface ConnectionInput {
  name: string;
  baseUrl: string;
  /** Null keeps the stored key. */
  apiKey: string | null;
}

export interface Connection {
  id: number;
  name: string;
  baseUrl: string;
  hasApiKey: boolean;
}

export interface ModelInfo {
  id: string;
  name: string | null;
  contextLength: number | null;
}

export interface ModelProfileInput {
  name: string;
  connectionId: number;
  model: string;
  contextTokens: number;
  maxOutputTokens: number | null;
  temperature: number | null;
  topP: number | null;
  extraBody: object | null;
}

export interface ModelProfile extends ModelProfileInput {
  id: number;
  /** Replies when no model is picked. */
  isDefault: boolean;
}

/** Either the next piece of the message, or why there won't be any more. */
export interface ImpersonationEvent {
  text: string;
  error: string | null;
}

export interface PresetInput {
  name: string;
  instructions: string;
  postHistoryInstructions: string;
  impersonationInstructions: string;
  summaryInstructions: string;
}

export interface Preset extends PresetInput {
  id: number;
  /** Used by chats that haven't picked a preset. There is always exactly one. */
  isDefault: boolean;
}

export interface Settings {
  loreScanMessages: number;
  summaryThresholdTokens: number | null;
  summaryModelProfileId: number | null;
}

export interface ChatListItem {
  id: number;
  title: string | null;
  character: Participant;
  branches: BranchListItem[];
  updatedAt: string;
}

export interface BranchListItem {
  id: number;
  name: string | null;
  parentBranchId: number | null;
  /** How many messages are shared with the parent branch. */
  forkPosition: number;
  messageCount: number;
  /** The beginning of the latest message. */
  preview: string;
  updatedAt: string;
}

export interface Chat {
  id: number;
  title: string | null;
  character: Participant;
  persona: Participant | null;
  /** Null for the default. */
  presetId: number | null;
  /** What all replies in the chat cost together, in dollars. */
  cost: number;
  createdAt: string;
  updatedAt: string;
  branches: Branch[];
}

/** Everything needed to show a chat. */
export interface OpenedChat {
  chat: Chat;
  branchId: number;
  history: BranchHistory;
}

/** What a chat would begin with. */
export interface NewChat {
  character: Participant;
  greetings: string[];
}

export interface StartChatInput {
  characterId: number;
  /** The index of the greeting to answer. */
  greeting: number;
  personaId: number | null;
  /** Null for the default. */
  presetId: number | null;
  content: string;
  modelProfileIds: number[];
}

/** What an import added. */
export interface ImportSummary {
  isNewCharacter: boolean;
  chats: number;
  /** Names of files that were skipped. */
  unreadableChats: string[];
}

export interface Participant {
  id: number;
  name: string;
  thumbnailUrl: string | null;
}

export interface Branch {
  id: number;
  name: string | null;
  parentBranchId: number | null;
  /** The last message shared with the parent branch. */
  forkMessageId: number | null;
  /** How many messages are shared with the parent branch. */
  forkPosition: number;
  headMessageId: number | null;
  messageCount: number;
  /** The beginning of the latest message. */
  preview: string;
  createdAt: string;
  updatedAt: string;
}

export interface BranchHistory {
  /** The message that the first one follows. Null if they start at the beginning. */
  after: number | null;
  messages: Message[];
  summaries: Summary[];
}

export interface Message {
  id: number;
  role: 'user' | 'assistant';
  content: string;
  /** Only there while and shortly after it is written. The server sends it separately. */
  reasoning?: string;
  status: 'complete' | 'generating' | 'stopped' | 'failed';
  generation: Generation | null;
  /** Ids of all replies to the same message, this one included. */
  alternates: number[];
  createdAt: string;
}

export interface Generation {
  profileName: string;
  model: string;
  hasReasoning: boolean;
  error: string | null;
  finishReason: string | null;
  /** The host that a router like OpenRouter picked. */
  provider: string | null;
  promptTokens: number | null;
  /** Part of the prompt tokens. */
  cachedTokens: number | null;
  completionTokens: number | null;
  /** Part of the completion tokens. */
  reasoningTokens: number | null;
  cost: number | null;
  firstTokenMs: number | null;
  totalMs: number | null;
}

export interface Summary {
  id: number;
  /** The last message the summary covers. */
  messageId: number;
  content: string;
}

/** Everything one model was used for on one day. */
export interface DailyUsage {
  /** In the user's time zone, like 2026-12-27. */
  date: string;
  model: string;
  requests: number;
  promptTokens: number;
  cachedTokens: number;
  completionTokens: number;
  reasoningTokens: number;
  cost: number;
}

export interface StartedReplies {
  messageIds: number[];
}

export interface Prompt {
  blocks: { name: string; content: string; tokens: number }[];
  messages: { role: 'system' | 'user' | 'assistant'; content: string }[];
  droppedMessages: number;
  tokens: number;
}
