import { PresenceOverlay } from '../../core/realtime/presence-overlay';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, effect, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { LucideCrown, LucideEye, LucideHourglass, LucideShieldOff, LucideSword } from '@lucide/angular';
import { Api, ApiError } from '../../core/api/api.service';
import { ParticipantStatus, RoomState } from '../../core/api/models';
import { SessionStore } from '../../core/auth/session.store';
import { ToastService } from '../../core/feedback/toast.service';
import { I18n, TranslatePipe } from '../../core/i18n/i18n.service';
import { RealtimeChannel } from '../../core/realtime/realtime-channel';
import { NxBadge } from '../../ui/badge';
import { NxButton } from '../../ui/button';
import { NxConnectionIndicator } from '../../ui/connection-indicator';
import { NxPanel } from '../../ui/panel';
import { ROLE, ROOM_STATUS } from '../master/status-labels';

type LobbyPhase = 'carregando' | 'aguardando' | 'na-sala' | 'sem-acesso';

/**
 * Sala do jogador. Enquanto o pedido está pendente, ouve a decisão do mestre pelo canal
 * da identidade; depois de aprovado, conecta-se à sala com o token emitido pelo servidor.
 */
@Component({
  selector: 'nx-lobby-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, NxPanel, NxBadge, NxButton, NxConnectionIndicator, TranslatePipe, LucideHourglass, LucideShieldOff, LucideCrown, LucideEye, LucideSword],
  template: `
    @switch (phase()) {
      @case ('carregando') {
        <div class="nx-skeleton mx-auto h-64 max-w-3xl"></div>
      }
      @case ('aguardando') {
        <section class="nx-panel nx-fade-in mx-auto max-w-xl p-10 text-center" aria-live="polite">
          <svg lucideHourglass [size]="40" [strokeWidth]="1.25" class="mx-auto animate-pulse text-accent" aria-hidden="true"></svg>
          <h1 class="nx-title mt-4 text-3xl">{{ 'sala.aguardandoTitulo' | t }}</h1>
          <p class="mt-2 text-muted">{{ 'sala.aguardandoDescricao' | t: { sala: state()?.roomName ?? '' } }}</p>
          <div class="mt-6 flex justify-center">
            <nx-connection-indicator [estado]="identityChannel?.state() ?? 'desconectado'" [latencia]="identityChannel?.latencyMs() ?? null" />
          </div>
        </section>
      }
      @case ('sem-acesso') {
        <section class="nx-panel nx-fade-in mx-auto max-w-xl p-10 text-center" role="alert">
          <svg lucideShieldOff [size]="40" [strokeWidth]="1.25" class="mx-auto text-danger" aria-hidden="true"></svg>
          <h1 class="nx-title mt-4 text-3xl">{{ 'sala.semAcessoTitulo' | t }}</h1>
          <p class="mt-2 text-muted">{{ i18n.t('sala.motivo.' + reason()) }}</p>
          <a nxButton variante="primario" class="mt-6" routerLink="/entrar">{{ 'sala.voltarEntrada' | t }}</a>
        </section>
      }
      @case ('na-sala') {
        @if (state(); as s) {
          <div class="flex flex-wrap items-end justify-between gap-4">
            <div>
              <p class="nx-eyebrow">{{ s.campaignName }}</p>
              <h1 class="nx-title mt-1 flex flex-wrap items-center gap-3 text-4xl">
                {{ s.roomName }}
                <nx-badge [tom]="roomStatus[s.status].tone" class="font-sans">{{ roomStatus[s.status].key | t }}</nx-badge>
              </h1>
            </div>
            <nx-connection-indicator [estado]="roomChannel?.state() ?? 'desconectado'" [latencia]="roomChannel?.latencyMs() ?? null" />
          </div>

          @if (s.status === 'Paused') {
            <p class="mt-4 rounded-lg border border-warning/40 bg-warning/10 p-3 text-sm text-warning" role="status">{{ 'sala.pausadaAviso' | t }}</p>
          }

          <div class="mt-6 grid gap-6 lg:grid-cols-[1fr_20rem]">
            <nx-panel [titulo]="'sala.quemEstaAqui' | t" [sobrelinha]="'sala.online' | t: { n: onlineCount() }">
              @if (s.members.length === 0) {
                <p class="text-sm text-muted">{{ 'sala.participantesOcultos' | t }}</p>
              } @else {
                <ul class="grid gap-3 sm:grid-cols-2" aria-live="polite">
                  @for (m of s.members; track m.participantId) {
                    <li class="flex items-center gap-3 rounded-lg border border-line bg-surface-2 p-3">
                      <span class="relative flex h-10 w-10 items-center justify-center rounded-full border border-line-strong text-accent" aria-hidden="true">
                        @switch (m.role) {
                          @case ('GameMaster') { <svg lucideCrown [size]="18"></svg> }
                          @case ('Spectator') { <svg lucideEye [size]="18"></svg> }
                          @default { <svg lucideSword [size]="18"></svg> }
                        }
                        <span class="absolute -bottom-0.5 -right-0.5 h-3 w-3 rounded-full border-2 border-surface-2" [class]="m.online ? 'bg-success' : 'bg-line-strong'"></span>
                      </span>
                      <span class="min-w-0">
                        <span class="block truncate font-medium">{{ m.displayName }}@if (m.participantId === s.me.participantId) { <span class="text-muted"> ({{ 'participante.voce' | t }})</span> }</span>
                        <span class="block text-xs text-muted">{{ role[m.role] | t }} · {{ (m.online ? 'participante.online' : 'participante.offline') | t }}</span>
                      </span>
                    </li>
                  }
                </ul>
              }
            </nx-panel>

            <nx-panel [titulo]="'sala.suasPermissoes' | t" [sobrelinha]="role[s.me.role] | t">
              <ul class="space-y-1.5 text-sm">
                @for (p of s.me.permissions; track p) {
                  <li class="flex items-center gap-2"><span class="h-1.5 w-1.5 rounded-full bg-secondary" aria-hidden="true"></span>{{ i18n.t('permissao.' + p) }}</li>
                }
              </ul>
              <p class="mt-4 text-xs text-muted">{{ 'sala.permissoesDica' | t }}</p>
            </nx-panel>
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
