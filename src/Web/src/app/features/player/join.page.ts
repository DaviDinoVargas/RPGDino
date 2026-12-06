import { formatCode } from './room-code';
import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { LucideDoorOpen, LucideLock, LucideRefreshCw, LucideUsers } from '@lucide/angular';
import { Api, ApiError } from '../../core/api/api.service';
import { PublicRoom, RoomLookup } from '../../core/api/models';
import { SessionStore } from '../../core/auth/session.store';
import { I18n, TranslatePipe } from '../../core/i18n/i18n.service';
import { TranslationKey } from '../../core/i18n/pt-br';
import { NxBadge } from '../../ui/badge';
import { NxButton } from '../../ui/button';
import { NxField } from '../../ui/field';
import { NxPanel } from '../../ui/panel';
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

/** Formata a entrada como XXXX-XXXX enquanto o jogador digita. */
@Component({
  selector: 'nx-join-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink, NxPanel, NxField, NxButton, NxSwitch, NxBadge, TranslatePipe, LucideDoorOpen, LucideLock, LucideUsers, LucideRefreshCw],
  template: `
    <div class="mx-auto grid max-w-5xl gap-8 lg:grid-cols-[1fr_20rem]">
      <section>
        <p class="nx-eyebrow">{{ 'entrada.sobrelinha' | t }}</p>
        <h1 class="nx-title mt-1 text-4xl sm:text-5xl">{{ 'entrada.titulo' | t }}</h1>
        <p class="mt-3 max-w-xl text-muted">{{ 'entrada.descricao' | t }}</p>

        @if (session.isHost()) {
          <p class="mt-4 rounded-lg border border-secondary/40 bg-secondary/10 p-3 text-sm">
            {{ 'entrada.ehMestre' | t }} <a routerLink="/mestre" class="text-accent underline">{{ 'nav.campanhas' | t }}</a>
          </p>
        }

        @if (!session.identity()) {
          <nx-panel class="mt-6" [titulo]="'entrada.quemEVoce' | t" [sobrelinha]="'entrada.passo1' | t">
            <form class="grid gap-4" (ngSubmit)="createIdentity()">
              <nx-field [rotulo]="'entrada.seuNome' | t" para="entrada-nome" [dica]="'entrada.seuNomeDica' | t">
                <input id="entrada-nome" name="nome" class="nx-input" [(ngModel)]="name" maxlength="40" autocomplete="nickname" required />
              </nx-field>
              <div class="flex justify-end">
                <button nxButton variante="primario" type="submit" [disabled]="busy() || !name.trim()">{{ 'comum.continuar' | t }}</button>
              </div>
            </form>
          </nx-panel>
        } @else {
          <nx-panel class="mt-6" [titulo]="'entrada.codigoTitulo' | t" [sobrelinha]="'entrada.ola' | t: { nome: session.displayName() }">
            <form class="grid gap-4" (ngSubmit)="join()">
              <nx-field [rotulo]="'entrada.codigo' | t" para="entrada-codigo" [erro]="lookupError()">
                <input id="entrada-codigo" name="codigo" class="nx-input nx-code text-2xl uppercase" placeholder="XXXX-XXXX"
                  [ngModel]="code()" (ngModelChange)="onCode($event)" maxlength="9" autocomplete="off" inputmode="text"
                  [attr.aria-invalid]="!!lookupError()" />
              </nx-field>

              @if (lookup(); as l) {
                <div class="nx-fade-in flex items-start gap-3 rounded-lg border border-line bg-surface-2 p-4" aria-live="polite">
                  <svg lucideDoorOpen [size]="22" class="mt-0.5 text-accent" aria-hidden="true"></svg>
                  <div class="min-w-0 flex-1">
                    <p class="nx-title text-xl">{{ l.name }}</p>
                    <p class="text-sm text-muted">{{ l.campaignName }}</p>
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
              <div class="flex justify-end">
                <button nxButton variante="primario" type="submit" [disabled]="busy() || !lookup()">{{ 'entrada.entrar' | t }}</button>
              </div>
            </form>
          </nx-panel>
        }
      </section>

      <aside>
        <nx-panel [titulo]="'entrada.publicas' | t">
          <button acoes nxButton variante="fantasma" tamanho="icone" type="button" (click)="loadPublic()" [attr.aria-label]="'comum.atualizar' | t">
            <svg lucideRefreshCw [size]="16"></svg>
          </button>
          @if (publicRooms().length === 0) {
            <p class="text-sm text-muted">{{ 'entrada.semPublicas' | t }}</p>
          } @else {
            <ul class="grid gap-2">
              @for (r of publicRooms(); track r.accessCode) {
                <li>
                  <button type="button" class="w-full rounded-lg border border-line p-3 text-left transition-colors hover:border-accent disabled:opacity-50"
                    [disabled]="!session.identity()" (click)="onCode(r.accessCode)">
                    <span class="flex items-center gap-2 font-medium">
                      {{ r.name }}
                      @if (r.requiresPassword) { <svg lucideLock [size]="13" class="text-muted" [attr.aria-label]="'entrada.comSenha' | t"></svg> }
                    </span>
                    <span class="mt-0.5 flex items-center gap-2 text-xs text-muted">
                      {{ r.campaignName }} · <svg lucideUsers [size]="12" aria-hidden="true"></svg> {{ r.players }}/{{ r.maxPlayers }}
                    </span>
                  </button>
                </li>
              }
            </ul>
          }
        </nx-panel>
      </aside>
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
