import { formatCode } from './room-code';
import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { LucideLock, LucideRefreshCw } from '@lucide/angular';
import { Api, ApiError } from '../../core/api/api.service';
import { PublicRoom, RoomLookup } from '../../core/api/models';
import { SessionStore } from '../../core/auth/session.store';
import { I18n, TranslatePipe } from '../../core/i18n/i18n.service';
import { TranslationKey } from '../../core/i18n/pt-br';
import { NxBadge } from '../../ui/badge';
import { NxButton } from '../../ui/button';
import { NxField } from '../../ui/field';
import { NxBrandMark } from '../../ui/brand-mark';
import { NxSwitch } from '../../ui/switch';
import { ROOM_STATUS } from '../master/status-labels';

const ERROR_KEYS: Record<string, TranslationKey> = {
  nao_encontrado: 'entrada.erro.codigo',
  proibido: 'entrada.erro.senha',
  participante_bloqueado: 'entrada.erro.bloqueado',
  sala_pausada: 'entrada.erro.pausada',
  sala_encerrada: 'entrada.erro.encerrada',
  espectadores_desativados: 'entrada.erro.espectadores',
  muitas_tentativas: 'entrada.erro.tentativas',
  sem_conexao: 'entrada.erro.conexao',
};

@Component({
  selector: 'nx-join-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink, NxBrandMark, NxField, NxButton, NxSwitch, NxBadge, TranslatePipe, LucideLock, LucideRefreshCw],
  template: `
    <div class="mx-auto max-w-[27rem] pt-6">
      <div class="nx-panel relative px-7 pb-7 pt-12">
        <!-- Lacre -->
        <span class="absolute -top-7 left-1/2 flex h-14 w-14 -translate-x-1/2 items-center justify-center rounded-full bg-seal text-[#f3dccd] shadow-[inset_0_0_0_3px_rgb(0_0_0/0.18),0_4px_10px_-4px_rgb(0_0_0/0.7)]" aria-hidden="true">
          <nx-brand-mark [tamanho]="28" />
        </span>

        <h1 class="nx-title text-center text-[2.4rem] leading-none">{{ 'entrada.titulo' | t }}</h1>
        <p class="mt-3 text-center text-muted">{{ 'entrada.descricao' | t }}</p>

        @if (session.isHost()) {
          <p class="mt-4 border-l-2 border-secondary pl-3 text-sm">
            {{ 'entrada.ehMestre' | t }} <a routerLink="/mestre" class="text-accent underline underline-offset-2">{{ 'nav.campanhas' | t }}</a>
          </p>
        }

        @if (!session.identity()) {
          <form class="mt-7 grid gap-5" (ngSubmit)="createIdentity()">
            <nx-field [rotulo]="'entrada.seuNome' | t" para="entrada-nome" [dica]="'entrada.seuNomeDica' | t">
              <input id="entrada-nome" name="nome" class="nx-input text-lg" [(ngModel)]="name" maxlength="40" autocomplete="nickname" required />
            </nx-field>
            <button nxButton variante="primario" class="w-full" type="submit" [disabled]="busy() || !name.trim()">{{ 'comum.continuar' | t }}</button>
            @if (joinError()) {
              <p class="text-sm text-danger" role="alert">{{ joinError() }}</p>
            }
          </form>
        } @else {
          <form class="mt-7 grid gap-5" (ngSubmit)="join()">
            <div>
              <label for="entrada-codigo" class="mb-1 flex items-baseline justify-between font-medium">
                {{ 'entrada.codigo' | t }}
                <span class="text-sm font-normal text-muted">{{ 'entrada.ola' | t: { nome: session.displayName() } }}</span>
              </label>
              <input id="entrada-codigo" name="codigo" class="nx-input nx-code py-3 text-center text-[1.9rem] uppercase" placeholder="XXXX-XXXX"
                [ngModel]="code()" (ngModelChange)="onCode($event)" maxlength="9" autocomplete="off" inputmode="text" spellcheck="false"
                [attr.aria-invalid]="!!lookupError()" [attr.aria-describedby]="lookupError() ? 'entrada-codigo-erro' : null" />
              @if (lookupError()) {
                <p id="entrada-codigo-erro" class="mt-1 text-sm text-danger" role="alert">{{ lookupError() }}</p>
              }
            </div>

            @if (lookup(); as l) {
              <div class="nx-fade-in flex items-center gap-3 border-y border-line py-3" aria-live="polite">
                <div class="min-w-0 flex-1">
                  <p class="nx-title truncate text-xl">{{ l.name }}</p>
                  <p class="truncate text-sm text-muted">{{ l.campaignName }}</p>
                </div>
                <nx-badge [tom]="roomStatus[l.status].tone">{{ roomStatus[l.status].key | t }}</nx-badge>
              </div>
              @if (l.requiresPassword) {
                <nx-field [rotulo]="'entrada.senha' | t" para="entrada-senha">
                  <input id="entrada-senha" name="senha" type="password" class="nx-input" [(ngModel)]="password" autocomplete="off" />
                </nx-field>
              }
              @if (l.allowSpectators) {
                <nx-switch id="entrada-espectador" [rotulo]="'entrada.espectador' | t" [descricao]="'entrada.espectadorDica' | t" [(ligado)]="asSpectator" />
              }
            }

            @if (joinError()) {
              <p class="text-sm text-danger" role="alert">{{ joinError() }}</p>
            }
            <button nxButton variante="primario" class="w-full" type="submit" [disabled]="busy() || !lookup()">{{ 'entrada.entrar' | t }}</button>
          </form>
        }
      </div>

      <section class="mt-10" aria-labelledby="publicas-titulo">
        <div class="flex items-center gap-3">
          <h2 id="publicas-titulo" class="nx-title nx-rule-head flex-1 text-xl">{{ 'entrada.publicas' | t }}</h2>
          <button nxButton variante="fantasma" tamanho="icone" type="button" (click)="loadPublic()" [attr.aria-label]="'comum.atualizar' | t" [title]="'comum.atualizar' | t">
            <svg lucideRefreshCw [size]="15"></svg>
          </button>
        </div>
        @if (publicRooms().length === 0) {
          <p class="mt-2 text-sm text-muted">{{ 'entrada.semPublicas' | t }}</p>
        } @else {
          <ul class="mt-1">
            @for (r of publicRooms(); track r.accessCode) {
              <li class="border-b border-line last:border-b-0">
                <button type="button" class="flex w-full items-center gap-3 px-1 py-2.5 text-left transition-colors hover:bg-surface disabled:opacity-50"
                  [disabled]="!session.identity()" (click)="onCode(r.accessCode)">
                  <span class="min-w-0 flex-1">
                    <span class="flex items-center gap-1.5 font-medium">
                      {{ r.name }}
                      @if (r.requiresPassword) { <svg lucideLock [size]="13" class="text-muted" [attr.aria-label]="'entrada.comSenha' | t"></svg> }
                    </span>
                    <span class="block truncate text-sm text-muted">{{ r.campaignName }}</span>
                  </span>
                  <span class="text-sm text-muted">{{ r.players }}/{{ r.maxPlayers }}</span>
                </button>
              </li>
            }
          </ul>
        }
      </section>
    </div>
  `,
})
export class JoinPage {
  readonly codigo = input<string>();
  protected readonly session = inject(SessionStore);
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly i18n = inject(I18n);

  protected readonly code = signal('');
  protected readonly lookup = signal<RoomLookup | null>(null);
  protected readonly lookupError = signal<string | null>(null);
  protected readonly joinError = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly publicRooms = signal<PublicRoom[]>([]);
  protected readonly roomStatus = ROOM_STATUS;
  protected readonly complete = computed(() => this.code().replace('-', '').length === 8);
  protected name = '';
  protected password = '';
  protected asSpectator = false;
  private lookupSeq = 0;

  constructor() {
    effect(() => {
      const fromRoute = this.codigo();
      if (fromRoute) {
        this.onCode(fromRoute);
      }
    });
    void this.loadPublic();
  }

  protected onCode(value: string): void {
    const formatted = formatCode(value);
    this.code.set(formatted);
    this.joinError.set(null);
    this.lookup.set(null);
    this.lookupError.set(null);
    if (this.complete() && this.session.identity()) {
      void this.doLookup(formatted);
    }
  }

  protected async createIdentity(): Promise<void> {
    this.busy.set(true);
    try {
      await this.session.registerPlayer(this.name.trim());
      if (this.complete()) {
        await this.doLookup(this.code());
      }
    } catch (e) {
      this.joinError.set(this.message(e));
    } finally {
      this.busy.set(false);
    }
  }

  protected async join(): Promise<void> {
    this.busy.set(true);
    this.joinError.set(null);
    try {
      const result = await this.api.join(this.code(), this.password || null, this.asSpectator);
      await this.router.navigate(['/sala', result.roomId]);
    } catch (e) {
      this.joinError.set(this.message(e));
    } finally {
      this.busy.set(false);
    }
  }

  protected async loadPublic(): Promise<void> {
    try {
      this.publicRooms.set(await this.api.publicRooms());
    } catch {
      this.publicRooms.set([]);
    }
  }

  private async doLookup(code: string): Promise<void> {
    const seq = ++this.lookupSeq;
    try {
      const found = await this.api.lookup(code);
      if (seq === this.lookupSeq) {
        this.lookup.set(found);
      }
    } catch (e) {
      if (seq === this.lookupSeq) {
        this.lookupError.set(this.message(e));
      }
    }
  }

  private message(error: unknown): string {
    const e = ApiError.from(error);
    const key = ERROR_KEYS[e.code];
    return key ? this.i18n.t(key) : e.message;
  }
}
