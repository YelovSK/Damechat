import { inject, Injectable } from '@angular/core';
import type { Observable } from 'rxjs';
import { Http } from './http';
import type { BranchHistory, Chat, ChatListItem, ImpersonationEvent, Message, NewChat, OpenedChat, Prompt, StartChatInput, StartedReplies } from './models';

@Injectable({ providedIn: 'root' })
export class ChatApi {
  private readonly http = inject(Http);

  list(): Promise<ChatListItem[]> {
    return this.http.get('/chats');
  }

  get(id: number): Promise<Chat> {
    return this.http.get(`/chats/${id}`);
  }

  /** Opens a branch, or the one used last when none is given. */
  open(id: number, branchId: number | null): Promise<OpenedChat> {
    return this.http.get(`/chats/${id}/open` + (branchId === null ? '' : `?branchId=${branchId}`));
  }

  /** Saves nothing. A chat only exists once its first message is sent. */
  getNew(characterId: number, personaId: number | null): Promise<NewChat> {
    return this.http.get(`/characters/${characterId}/new-chat` + (personaId === null ? '' : `?personaId=${personaId}`));
  }

  /** Creates a chat with its first message and returns its id. */
  start(input: StartChatInput): Promise<number> {
    return this.http.post('/chats', input);
  }

  rename(id: number, name: string): Promise<void> {
    return this.http.put(`/chats/${id}/name`, { name });
  }

  setPersona(id: number, personaId: number | null): Promise<void> {
    return this.http.put(`/chats/${id}/persona`, { personaId });
  }

  setPreset(id: number, presetId: number | null): Promise<void> {
    return this.http.put(`/chats/${id}/preset`, { presetId });
  }

  delete(id: number): Promise<void> {
    return this.http.delete(`/chats/${id}`);
  }

  createBranch(chatId: number, parentBranchId: number, messageId: number): Promise<number> {
    return this.http.post(`/chats/${chatId}/branches`, { parentBranchId, messageId });
  }

  renameBranch(id: number, name: string): Promise<void> {
    return this.http.put(`/branches/${id}/name`, { name });
  }

  deleteBranch(id: number): Promise<void> {
    return this.http.delete(`/branches/${id}`);
  }

  /** Leaves out what the path to the message `after` has in common with the branch. */
  getHistory(branchId: number, after: number | null): Promise<BranchHistory> {
    return this.http.get(`/branches/${branchId}/messages` + (after === null ? '' : `?after=${after}`));
  }

  /** Goes on from the message `after`, which is the latest reply or an alternate of it. */
  send(branchId: number, after: number | null, content: string, modelProfileIds: number[]): Promise<StartedReplies> {
    return this.http.post(`/branches/${branchId}/messages`, { after, content, modelProfileIds });
  }

  reply(branchId: number, modelProfileIds: number[]): Promise<StartedReplies> {
    return this.http.post(`/branches/${branchId}/replies`, { modelProfileIds });
  }

  /** Writes the user's next message without saving it. */
  impersonate(branchId: number, directions: string, modelProfileId: number | null): Observable<ImpersonationEvent> {
    return this.http.stream(`/branches/${branchId}/impersonation`, { directions, modelProfileId });
  }

  stop(messageId: number): Promise<void> {
    return this.http.post(`/replies/${messageId}/stop`);
  }

  swipe(branchId: number, messageId: number): Promise<void> {
    return this.http.put(`/branches/${branchId}/head`, { messageId });
  }

  /** All replies to the same message, this one included. */
  getAlternates(messageId: number): Promise<Message[]> {
    return this.http.get(`/messages/${messageId}/alternates`);
  }

  getReasoning(messageId: number): Promise<string> {
    return this.http.get(`/messages/${messageId}/reasoning`);
  }

  editMessage(id: number, content: string): Promise<void> {
    return this.http.put(`/messages/${id}`, { content });
  }

  deleteMessage(branchId: number, messageId: number): Promise<void> {
    return this.http.delete(`/branches/${branchId}/messages/${messageId}`);
  }

  editSummary(id: number, content: string): Promise<void> {
    return this.http.put(`/summaries/${id}`, { content });
  }

  deleteSummary(id: number): Promise<void> {
    return this.http.delete(`/summaries/${id}`);
  }

  previewPrompt(branchId: number, modelProfileId: number | null): Promise<Prompt> {
    return this.http.get(`/branches/${branchId}/prompt` + (modelProfileId ? `?modelProfileId=${modelProfileId}` : ''));
  }
}
