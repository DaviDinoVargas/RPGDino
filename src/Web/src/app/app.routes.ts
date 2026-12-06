import { Routes } from '@angular/router';
import { hostGuard, startRedirect } from './core/guards';

export const routes: Routes = [
  { path: '', pathMatch: 'full', canActivate: [startRedirect], children: [] },
  {
    path: 'mestre',
    canActivate: [hostGuard],
    children: [
      { path: '', loadComponent: () => import('./features/master/campaigns.page').then((m) => m.CampaignsPage) },
      { path: 'campanhas/:id', loadComponent: () => import('./features/master/campaign.page').then((m) => m.CampaignPage) },
      { path: 'salas/:id', loadComponent: () => import('./features/master/room-console.page').then((m) => m.RoomConsolePage) },
      { path: 'configuracoes', loadComponent: () => import('./features/master/settings.page').then((m) => m.SettingsPage) },
      { path: 'auditoria', loadComponent: () => import('./features/master/audit.page').then((m) => m.AuditPage) },
    ],
  },
  { path: 'entrar', loadComponent: () => import('./features/player/join.page').then((m) => m.JoinPage) },
  { path: 'entrar/:codigo', loadComponent: () => import('./features/player/join.page').then((m) => m.JoinPage) },
  { path: 'sala/:id', loadComponent: () => import('./features/player/lobby.page').then((m) => m.LobbyPage) },
  { path: 'preferencias', loadComponent: () => import('./features/shared/preferences.page').then((m) => m.PreferencesPage) },
  { path: '**', loadComponent: () => import('./features/shared/not-found.page').then((m) => m.NotFoundPage) },
];
