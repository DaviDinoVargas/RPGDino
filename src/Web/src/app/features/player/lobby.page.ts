import { PresenceOverlay } from '../../core/realtime/presence-overlay';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, effect, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Api, ApiError } from '../../core/api/api.service';
import { ParticipantStatus, RoomState } from '../../core/api/models';
import { SessionStore } from '../../core/auth/session.store';
import { ToastService } from '../../core/feedback/toast.service';
import { I18n, TranslatePipe } from '../../core/i18n/i18n.service';
import { RealtimeChannel } from '../../core/realtime/realtime-channel';
import { NxBadge } from '../../ui/badge';
import { NxButton } from '../../ui/button';
import { NxConnectionIndicator } from '../../ui/connection-indicator';
import { NxPageHeader } from '../../ui/page-header';
import { ROLE, ROOM_STATUS } from '../master/status-labels';

type LobbyPhase = 'carregando' | 'aguardando' | 'na-sala' | 'sem-acesso';

/**
 * Sala do jogador. Enquanto o pedido está pendente, ouve a decisão do mestre pelo canal
 * da identidade; depois de aprovado, conecta-se à sala com o token emitido pelo servidor.
 */
@Component({
  selector: 'nx-lobby-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, NxPageHeader, NxBadge, NxButton, NxConnectionIndicator, TranslatePipe],
  template: `
    @switch (phase()) {
      @case ('carregando') {
        <div class="nx-skeleton mx-auto h-56 max-w-md"></div>
      }
      @case ('aguardando') {
        <section class="nx-panel nx-fade-in mx-auto max-w-md border-t-[3px] border-t-accent px-8 py-9" aria-live="polite">
          <p class="nx-sc text-xs">{{ state()?.roomName ?? '' }}</p>
          <h1 class="nx-title mt-1 text-3xl">{{ 'sala.aguardandoTitulo' | t }}</h1>
          <p class="mt-3 text-muted">{{ 'sala.aguardandoDescricao' | t: { sala: state()?.roomName ?? '' } }}</p>
          <div class="mt-6 border-t border-line pt-4">
            <nx-connection-indicator [estado]="identityChannel?.state() ?? 'desconectado'" [latencia]="identityChannel?.latencyMs() ?? null" />
          </div>
        </section>
      }
      @case ('sem-acesso') {
        <section class="nx-panel nx-fade-in mx-auto max-w-md border-t-[3px] border-t-seal px-8 py-9" role="alert">
          <h1 class="nx-title text-3xl">{{ 'sala.semAcessoTitulo' | t }}</h1>
          <p class="mt-3 text-muted">{{ i18n.t('sala.motivo.' + reason()) }}</p>
          <a nxButton variante="primario" class="mt-6" routerLink="/entrar">{{ 'sala.voltarEntrada' | t }}</a>
        </section>
      }
      @case ('na-sala') {
        @if (state(); as s) {
          <nx-page-header [titulo]="s.roomName">
            <p contexto class="mb-3 flex flex-wrap items-center gap-3">
              <span class="nx-sc">{{ s.campaignName }}</span>
              <nx-badge [tom]="roomStatus[s.status].tone">{{ roomStatus[s.status].key | t }}</nx-badge>
            </p>
            <nx-connection-indicator [estado]="roomChannel?.state() ?? 'desconectado'" [latencia]="roomChannel?.latencyMs() ?? null" />
          </nx-page-header>

          @if (s.status === 'Paused') {
            <p class="mt-6 border-l-[3px] border-warning bg-warning/10 py-3 pl-4 pr-3 text-warning" role="status">{{ 'sala.pausadaAviso' | t }}</p>
          }

          <div class="mt-8 grid gap-x-12 gap-y-10 lg:grid-cols-[minmax(0,1fr)_17rem]">
            <section aria-labelledby="mesa-titulo">
              <h2 id="mesa-titulo" class="nx-title nx-rule-head text-2xl">{{ 'sala.quemEstaAqui' | t }}</h2>
              @if (s.members.length === 0) {
                <p class="mt-3 text-muted">{{ 'sala.participantesOcultos' | t }}</p>
              } @else {
                <ul class="mt-2" aria-live="polite">
                  @for (m of s.members; track m.participantId) {
                    <li class="flex items-center gap-3 border-b border-line py-3 last:border-b-0">
                      <span class="relative flex h-9 w-9 shrink-0 items-center justify-center rounded-[3px] bg-surface-2 font-display text-lg"
                        [class.text-accent]="m.role === 'GameMaster'" aria-hidden="true">
                        {{ m.displayName.charAt(0).toUpperCase() }}
                        <span class="absolute -bottom-1 -right-1 h-2.5 w-2.5 rounded-[1px] ring-2 ring-bg" [class]="m.online ? 'bg-success' : 'bg-line-strong'"></span>
                      </span>
                      <span class="min-w-0 flex-1">
                        <span class="block truncate text-[1.05rem] font-medium">{{ m.displayName }}</span>
                        <span class="block text-sm text-muted">{{ role[m.role] | t }}, {{ (m.online ? 'participante.online' : 'participante.offline') | t }}</span>
                      </span>
                      @if (m.participantId === s.me.participantId) {
                        <span class="nx-sc text-xs">{{ 'participante.voce' | t }}</span>
                      }
                    </li>
                  }
                </ul>
              }
            </section>

            <aside aria-labelledby="permissoes-titulo">
              <h2 id="permissoes-titulo" class="nx-title nx-rule-head text-2xl">{{ 'sala.suasPermissoes' | t }}</h2>
              <ul class="mt-3 space-y-1.5">
                @for (p of s.me.permissions; track p) {
                  <li class="flex items-baseline gap-2.5"><span class="h-1.5 w-1.5 shrink-0 translate-y-[-2px] rounded-[1px] bg-secondary" aria-hidden="true"></span>{{ i18n.t('permissao.' + p) }}</li>
                }
              </ul>
              <p class="mt-4 text-sm text-muted">{{ 'sala.permissoesDica' | t }}</p>
            </aside>
          </div>
        }
      }
    }
  `,
})
export class LobbyPage {
  readonly id = input.required<string>();
  protected readonly i18n = inject(I18n);
  private readonly api = inject(Api);
  private readonly session = inject(SessionStore);
  private readonly toast = inject(ToastService);

  protected readonly state = signal<RoomState | null>(null);
  protected readonly phase = signal<LobbyPhase>('carregando');
  protected readonly reason = signal<string>('Kicked');
  protected readonly roomStatus = ROOM_STATUS;
  private readonly presence = new PresenceOverlay();
  protected readonly role = ROLE;
  protected readonly onlineCount = computed(() => this.state()?.members.filter((m) => m.online).length ?? 0);
  protected identityChannel: RealtimeChannel | null = null;
  protected roomChannel: RealtimeChannel | null = null;

  constructor() {
    effect(() => void this.enter(this.id()));
    inject(DestroyRef).onDestroy(() => void this.stopAll());
  }

  private async enter(roomId: string): Promise<void> {
    await this.stopAll();
    this.presence.reset();
    try {
      const state = await this.api.roomState(roomId);
      this.state.set(state);
      await this.applyStatus(roomId, state.me.status);
    } catch (e) {
      const error = ApiError.from(e);
      this.reason.set(error.status === 401 ? 'identidade_revogada' : 'sem_acesso');
      this.phase.set('sem-acesso');
    }
  }

  private async applyStatus(roomId: string, status: ParticipantStatus): Promise<void> {
    if (status === 'Approved') {
      await this.connectRoom(roomId);
    } else if (status === 'Pending') {
      this.phase.set('aguardando');
      await this.connectIdentity(roomId);
    } else {
      this.reason.set(status);
      this.phase.set('sem-acesso');
    }
  }

  private async connectIdentity(roomId: string): Promise<void> {
    const channel = new RealtimeChannel(async () => (await this.session.identityToken()) ?? '');
    channel.on<{ roomId: string; status: ParticipantStatus }>('decisaoDeEntrada', (msg) => {
      if (msg.roomId === roomId) {
        void channel.stop().then(() => this.applyStatus(roomId, msg.status));
        if (msg.status === 'Approved') {
          this.toast.show(this.i18n.t('sala.aprovado'), 'sucesso');
        }
      }
    });
    // Se a decisão aconteceu enquanto a conexão caía, a reconexão confere o estado no servidor.
    channel.onReconnected(() => void this.refreshPending(roomId));
    this.identityChannel = channel;
    await channel.start();
  }

  private async refreshPending(roomId: string): Promise<void> {
    const state = await this.api.roomState(roomId);
    this.state.set(state);
    if (state.me.status !== 'Pending') {
      await this.identityChannel?.stop();
      await this.applyStatus(roomId, state.me.status);
    }
  }

  private async connectRoom(roomId: string): Promise<void> {
    try {
      await this.session.roomToken(roomId, true);
    } catch (e) {
      this.reason.set(ApiError.from(e).code === 'sala_encerrada' ? 'sala_encerrada' : 'sem_acesso');
      this.phase.set('sem-acesso');
      return;
    }

    const channel = new RealtimeChannel(() => this.session.roomToken(roomId));
    channel.on('salaAlterada', () => void this.refreshState(channel));
    channel.on<{ participantId: string; online: boolean }>('presencaAlterada', (msg) => {
      this.presence.record(msg.participantId, msg.online);
      const current = this.state();
      if (current) {
        this.setState(current);
      }
    });
    channel.on<{ reason: string }>('acessoRevogado', (msg) => {
      this.session.forgetRoom(roomId);
      this.reason.set(msg.reason);
      this.phase.set('sem-acesso');
      void channel.stop();
    });
    channel.onReconnected(() => {
      this.presence.reset();
      void this.refreshState(channel);
    });
    this.roomChannel = channel;
    await channel.start();
    await this.refreshState(channel);
    this.phase.set('na-sala');
  }

  private setState(state: RoomState): void {
    this.state.set({ ...state, members: this.presence.apply(state.members, (m) => m.participantId) });
  }

  /** Estado autorizado vindo do servidor; descarta a projeção anterior por completo. */
  private async refreshState(channel: RealtimeChannel): Promise<void> {
    try {
      this.setState(await channel.invoke<RoomState>('GetState'));
    } catch {
      // A reconexão automática tentará novamente.
    }
  }

  private async stopAll(): Promise<void> {
    await Promise.all([this.identityChannel?.stop(), this.roomChannel?.stop()]);
    this.identityChannel = null;
    this.roomChannel = null;
  }
}
