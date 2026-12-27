import type { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'chats' },
  { path: 'chats', loadComponent: () => import('./pages/chats/chats.component').then((m) => m.ChatsComponent) },
  { path: 'chats/:chatId', loadComponent: () => import('./pages/chat/chat.component').then((m) => m.ChatComponent) },
  { path: 'chats/:chatId/:branchId', loadComponent: () => import('./pages/chat/chat.component').then((m) => m.ChatComponent) },
  { path: 'characters', loadComponent: () => import('./pages/characters/characters.component').then((m) => m.CharactersComponent) },
  { path: 'characters/:id', loadComponent: () => import('./pages/characters/character-editor.component').then((m) => m.CharacterEditorComponent) },
  { path: 'characters/:id/chat', loadComponent: () => import('./pages/chat/new-chat.component').then((m) => m.NewChatComponent) },
  { path: 'lorebooks', loadComponent: () => import('./pages/lorebooks/lorebooks.component').then((m) => m.LorebooksComponent) },
  { path: 'lorebooks/:id', loadComponent: () => import('./pages/lorebooks/lorebook-editor.component').then((m) => m.LorebookEditorComponent) },
  { path: 'stats', loadComponent: () => import('./pages/stats/stats.component').then((m) => m.StatsComponent) },
  { path: 'settings', loadComponent: () => import('./pages/settings/settings.component').then((m) => m.SettingsComponent) },
];
