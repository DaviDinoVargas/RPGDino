import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { LucideSlidersHorizontal } from '@lucide/angular';
import { SessionStore } from './core/auth/session.store';
import { BrandStore } from './core/brand.store';
import { TranslatePipe } from './core/i18n/i18n.service';
import { NxBrandMark } from './ui/brand-mark';
import { NxToastHost } from './ui/toast-host';

const NAV_ITEM =
  'relative flex items-center px-5 py-2 text-[1.02rem] text-muted transition-colors hover:text-ink ' +
  "before:absolute before:inset-y-1.5 before:left-0 before:w-[3px] before:content-['']";

@Component({
  selector: 'nx-root',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, NxToastHost, NxBrandMark, TranslatePipe, LucideSlidersHorizontal],
  template: `
    <a href="#conteudo" class="sr-only-focusable fixed left-2 top-2 z-50 rounded-[3px] bg-accent px-3 py-2 text-on-accent">
      {{ 'comum.pularParaConteudo' | t }}
    </a>

    @if (session.isHost()) {
      <div class="lg:grid lg:min-h-dvh lg:grid-cols-[14.5rem_minmax(0,1fr)]">
        <!-- Lombada: navegação do mestre -->
        <aside class="border-b border-line bg-surface lg:sticky lg:top-0 lg:flex lg:h-dvh lg:flex-col lg:border-b-0 lg:border-r">
          <div class="flex items-center gap-3 px-5 py-4 lg:py-6">
            <a routerLink="/mestre" class="flex items-center gap-2.5 text-ink">
              <nx-brand-mark class="text-accent" [tamanho]="30" />
              <span class="nx-title text-[1.35rem] leading-none">{{ brand.productName() }}</span>
            </a>
            <a routerLink="/preferencias" class="ml-auto inline-flex h-8 w-8 items-center justify-center rounded-[3px] text-muted hover:bg-surface-2 hover:text-ink lg:hidden"
              [attr.aria-label]="'nav.preferencias' | t">
              <svg lucideSlidersHorizontal [size]="17" aria-hidden="true"></svg>
            </a>
          </div>

          <nav class="flex overflow-x-auto lg:block" [attr.aria-label]="'nav.principal' | t">
            <p class="nx-sc hidden px-5 pb-1 text-xs lg:block">{{ 'modo.mestre' | t }}</p>
            @for (item of masterNav; track item.link) {
              <a [routerLink]="item.link" [class]="navItem" routerLinkActive="!text-ink bg-surface-2 before:bg-seal"
                [routerLinkActiveOptions]="{ exact: item.exact }">
                {{ item.label | t }}
              </a>
            }
          </nav>

          <div class="mt-auto hidden border-t border-line px-5 py-4 text-sm lg:block">
            <p class="truncate text-ink">{{ session.displayName() }}</p>
            <div class="mt-1 flex items-center justify-between text-muted">
              <a routerLink="/preferencias" routerLinkActive="text-accent" class="hover:text-ink">{{ 'nav.preferencias' | t }}</a>
              @if (brand.version()) {
                <span class="nx-num">v{{ brand.version() }}</span>
              }
            </div>
          </div>
        </aside>

        <div class="min-w-0">
          @if (!brand.online()) {
            <div class="border-b border-danger/40 bg-danger/10 px-6 py-2 text-sm text-danger" role="alert">{{ 'comum.servidorIndisponivel' | t }}</div>
          }
          <main id="conteudo" class="mx-auto max-w-6xl px-5 py-8 sm:px-8 lg:py-10" tabindex="-1">
            <router-outlet />
          </main>
        </div>
      </div>
    } @else {
      <header class="border-b border-line">
        <div class="mx-auto flex h-14 max-w-5xl items-center gap-2.5 px-5">
          <a routerLink="/entrar" class="flex items-center gap-2.5 text-ink">
            <nx-brand-mark class="text-accent" [tamanho]="26" />
            <span class="nx-title text-xl leading-none">{{ brand.productName() }}</span>
          </a>
          <span class="ml-auto hidden text-sm text-muted sm:inline">{{ session.displayName() }}</span>
          <a routerLink="/preferencias" class="inline-flex h-8 w-8 items-center justify-center rounded-[3px] text-muted hover:bg-surface-2 hover:text-ink sm:ml-2"
            [class.ml-auto]="!session.displayName()" [attr.aria-label]="'nav.preferencias' | t" [title]="'nav.preferencias' | t">
            <svg lucideSlidersHorizontal [size]="17" aria-hidden="true"></svg>
          </a>
        </div>
      </header>
      @if (!brand.online()) {
        <div class="border-b border-danger/40 bg-danger/10 px-5 py-2 text-center text-sm text-danger" role="alert">{{ 'comum.servidorIndisponivel' | t }}</div>
      }
      <main id="conteudo" class="mx-auto max-w-5xl px-5 py-10" tabindex="-1">
        <router-outlet />
      </main>
    }
    <nx-toast-host />
  `,
})
export class App {
  protected readonly session = inject(SessionStore);
  protected readonly brand = inject(BrandStore);
  protected readonly navItem = NAV_ITEM;
  protected readonly masterNav = [
    { link: '/mestre', label: 'nav.campanhas', exact: true },
    { link: '/mestre/auditoria', label: 'nav.auditoria', exact: false },
    { link: '/mestre/configuracoes', label: 'nav.configuracoes', exact: false },
  ] as const;
}
