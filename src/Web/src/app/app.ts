import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { LucideHexagon, LucideScrollText, LucideSettings2, LucideSlidersHorizontal, LucideSwords } from '@lucide/angular';
import { SessionStore } from './core/auth/session.store';
import { BrandStore } from './core/brand.store';
import { TranslatePipe } from './core/i18n/i18n.service';
import { NxToastHost } from './ui/toast-host';

@Component({
  selector: 'nx-root',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    NxToastHost,
    TranslatePipe,
    LucideHexagon,
    LucideSwords,
    LucideScrollText,
    LucideSettings2,
    LucideSlidersHorizontal,
  ],
  template: `
    <a href="#conteudo" class="sr-only-focusable fixed left-2 top-2 z-50 rounded bg-accent px-3 py-2 text-on-accent">
      {{ 'comum.pularParaConteudo' | t }}
    </a>
    <header class="sticky top-0 z-30 border-b border-line bg-bg/85 backdrop-blur">
      <div class="mx-auto flex h-16 max-w-7xl items-center gap-6 px-4 sm:px-6">
        <a [routerLink]="session.isHost() ? '/mestre' : '/entrar'" class="flex items-center gap-3 text-ink">
          <svg lucideHexagon [size]="30" [strokeWidth]="1.25" class="text-accent" aria-hidden="true"></svg>
          <span class="leading-none">
            <span class="nx-title block text-xl">{{ brand.productName() }}</span>
            <span class="nx-eyebrow block text-[0.6rem]">{{ session.isHost() ? ('modo.mestre' | t) : ('modo.jogador' | t) }}</span>
          </span>
        </a>

        @if (session.isHost()) {
          <nav class="hidden items-center gap-1 sm:flex" [attr.aria-label]="'nav.principal' | t">
            @for (item of masterNav; track item.link) {
              <a
                [routerLink]="item.link"
                routerLinkActive="!text-accent border-accent"
                [routerLinkActiveOptions]="{ exact: item.exact }"
                class="flex h-16 items-center gap-2 border-b-2 border-transparent px-3 text-sm text-muted transition-colors hover:text-ink"
              >
                @switch (item.icon) {
                  @case ('campanhas') { <svg lucideSwords [size]="16" aria-hidden="true"></svg> }
                  @case ('auditoria') { <svg lucideScrollText [size]="16" aria-hidden="true"></svg> }
                  @default { <svg lucideSettings2 [size]="16" aria-hidden="true"></svg> }
                }
                {{ item.label | t }}
              </a>
            }
          </nav>
        }

        <div class="ml-auto flex items-center gap-3">
          @if (session.displayName()) {
            <span class="hidden text-sm text-muted md:inline">{{ session.displayName() }}</span>
          }
          <a
            routerLink="/preferencias"
            class="inline-flex h-9 w-9 items-center justify-center rounded-lg text-muted hover:bg-surface-2 hover:text-ink"
            [attr.aria-label]="'nav.preferencias' | t"
            [title]="'nav.preferencias' | t"
          >
            <svg lucideSlidersHorizontal [size]="18" aria-hidden="true"></svg>
          </a>
        </div>
      </div>
      @if (session.isHost()) {
        <nav class="flex gap-1 overflow-x-auto border-t border-line px-2 sm:hidden" [attr.aria-label]="'nav.principal' | t">
          @for (item of masterNav; track item.link) {
            <a [routerLink]="item.link" routerLinkActive="!text-accent" [routerLinkActiveOptions]="{ exact: item.exact }" class="px-3 py-2 text-sm text-muted">
              {{ item.label | t }}
            </a>
          }
        </nav>
      }
    </header>

    @if (!brand.online()) {
      <div class="border-b border-danger/40 bg-danger/10 px-4 py-2 text-center text-sm text-danger" role="alert">
        {{ 'comum.servidorIndisponivel' | t }}
      </div>
    }

    <main id="conteudo" class="mx-auto max-w-7xl px-4 py-8 sm:px-6" tabindex="-1">
      <router-outlet />
    </main>
    <nx-toast-host />
  `,
})
export class App {
  protected readonly session = inject(SessionStore);
  protected readonly brand = inject(BrandStore);
  protected readonly masterNav = [
    { link: '/mestre', label: 'nav.campanhas', icon: 'campanhas', exact: true },
    { link: '/mestre/auditoria', label: 'nav.auditoria', icon: 'auditoria', exact: false },
    { link: '/mestre/configuracoes', label: 'nav.configuracoes', icon: 'configuracoes', exact: false },
  ] as const;
}
