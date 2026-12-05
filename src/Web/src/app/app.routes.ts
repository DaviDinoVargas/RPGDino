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
    ],
  },
  { path: 'preferencias', loadComponent: () => import('./features/shared/preferences.page').then((m) => m.PreferencesPage) },
  { path: '**', loadComponent: () => import('./features/shared/not-found.page').then((m) => m.NotFoundPage) },
];
