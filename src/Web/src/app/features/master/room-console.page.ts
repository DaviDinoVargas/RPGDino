import { PresenceOverlay } from '../../core/realtime/presence-overlay';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, effect, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import {
  LucideArrowLeft, LucideBan, LucideCheck, LucideCopy, LucideKeyRound, LucidePause, LucidePlay,
  LucideRefreshCw, LucideShieldCheck, LucideSquare, LucideUserMinus, LucideUserRoundCheck, LucideX,
} from '@lucide/angular';
import { Api, ApiError } from '../../core/api/api.service';
import { ASSIGNABLE_PERMISSIONS, CreateRoom, ParticipantAdmin, RoomAdmin, RoomInvite } from '../../core/api/models';
import { SessionStore } from '../../core/auth/session.store';
import { ToastService } from '../../core/feedback/toast.service';
import { I18n, TranslatePipe } from '../../core/i18n/i18n.service';
import { RealtimeChannel } from '../../core/realtime/realtime-channel';
import { NxBadge } from '../../ui/badge';
import { NxButton } from '../../ui/button';
import { Confirm } from '../../ui/confirm-dialog';
import { NxConnectionIndicator } from '../../ui/connection-indicator';
import { NxField } from '../../ui/field';
import { NxPanel } from '../../ui/panel';
import { NxQrImage } from '../../ui/qr-image';
import { RoomForm } from './room-form';
import { PARTICIPANT_STATUS, ROLE, ROOM_STATUS } from './status-labels';

type ParticipantCommand = 'aprovar' | 'rejeitar' | 'expulsar' | 'bloquear' | 'desbloquear';

@Component({
  selector: 'nx-room-console-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink, FormsModule, NxPanel, NxButton, NxBadge, NxField, NxQrImage, NxConnectionIndicator, RoomForm, TranslatePipe,
    LucideArrowLeft, LucideCopy, LucideRefreshCw, LucidePause, LucidePlay, LucideSquare, LucideCheck, LucideX,
    LucideUserMinus, LucideBan, LucideUserRoundCheck, LucideKeyRound, LucideShieldCheck,
  ],
  template: `
    @if (room(); as r) {
      <a [routerLink]="['/mestre/campanhas', r.campaignId]" class="inline-flex items-center gap-1.5 text-sm text-muted hover:text-accent">
        <svg lucideArrowLeft [size]="16" aria-hidden="true"></svg> {{ 'sala.voltarCampanha' | t }}
      </a>

      <div class="mt-3 flex flex-wrap items-end justify-between gap-4">
        <div>
          <p class="nx-eyebrow flex items-center gap-3">
            {{ 'sala.console' | t }}
            <nx-connection-indicator [estado]="channel?.state() ?? 'desconectado'" [latencia]="channel?.latencyMs() ?? null" />
          </p>
          <h1 class="nx-title mt-1 flex flex-wrap items-center gap-3 text-4xl">
            {{ r.name }}
            <nx-badge [tom]="roomStatus[r.status].tone" class="font-sans">{{ roomStatus[r.status].key | t }}</nx-badge>
          </h1>
        </div>
        <div class="flex flex-wrap gap-2">
          @if (r.status === 'Open') {
            <button nxButton type="button" (click)="roomCommand('pausar')"><svg lucidePause [size]="16" aria-hidden="true"></svg>{{ 'sala.pausar' | t }}</button>
          }
          @if (r.status === 'Paused') {
            <button nxButton variante="primario" type="button" (click)="roomCommand('retomar')"><svg lucidePlay [size]="16" aria-hidden="true"></svg>{{ 'sala.retomar' | t }}</button>
          }
          @if (r.status === 'Closed') {
            <button nxButton variante="primario" type="button" (click)="roomCommand('retomar')"><svg lucidePlay [size]="16" aria-hidden="true"></svg>{{ 'sala.reabrir' | t }}</button>
          } @else {
            <button nxButton variante="perigo" type="button" (click)="closeRoom()"><svg lucideSquare [size]="14" aria-hidden="true"></svg>{{ 'sala.encerrar' | t }}</button>
          }
        </div>
      </div>

      <div class="mt-6 grid gap-6 xl:grid-cols-[1fr_24rem]">
        <div class="grid content-start gap-6">
          @if (pending().length > 0) {
            <nx-panel class="border-accent/50" [titulo]="'sala.pedidosTitulo' | t" [sobrelinha]="'sala.pedidos' | t: { n: pending().length }">
              <ul class="divide-y divide-line" aria-live="polite">
                @for (p of pending(); track p.id) {
                  <li class="flex flex-wrap items-center gap-3 py-3">
                    <div class="min-w-0 flex-1">
                      <p class="font-medium">{{ p.displayName }}</p>
                      <p class="text-xs text-muted">{{ role[p.role] | t }} · {{ i18n.date(p.requestedAt) }}</p>
                    </div>
                    <button nxButton variante="primario" tamanho="sm" type="button" (click)="participant(p, 'aprovar')">
                      <svg lucideCheck [size]="15" aria-hidden="true"></svg>{{ 'participante.aprovar' | t }}
                    </button>
                    <button nxButton variante="fantasma" tamanho="sm" type="button" (click)="participant(p, 'rejeitar')">
                      <svg lucideX [size]="15" aria-hidden="true"></svg>{{ 'participante.rejeitar' | t }}
                    </button>
                  </li>
                }
              </ul>
            </nx-panel>
          }

          <nx-panel [titulo]="'sala.participantes' | t" [sobrelinha]="'sala.jogadores' | t: { n: approvedPlayers(), max: r.maxPlayers }">
            <ul class="divide-y divide-line">
              @for (p of approved(); track p.id) {
                <li class="py-3">
                  <div class="flex flex-wrap items-center gap-3">
                    <span class="relative flex h-9 w-9 shrink-0 items-center justify-center rounded-full border border-line-strong bg-surface-2 text-sm font-semibold" aria-hidden="true">
                      {{ p.displayName.charAt(0).toUpperCase() }}
                      <span class="absolute -bottom-0.5 -right-0.5 h-3 w-3 rounded-full border-2 border-surface" [class]="p.online ? 'bg-success' : 'bg-line-strong'"></span>
                    </span>
                    <div class="min-w-0 flex-1">
                      <p class="font-medium">{{ p.displayName }}</p>
                      <p class="text-xs text-muted">{{ role[p.role] | t }} · {{ (p.online ? 'participante.online' : 'participante.offline') | t }}</p>
                    </div>
                    @if (p.role !== 'GameMaster') {
                      <label class="sr-only" [for]="'papel-' + p.id">{{ 'participante.papelRotulo' | t: { nome: p.displayName } }}</label>
                      <select [id]="'papel-' + p.id" class="nx-input h-8 w-auto py-0 text-sm" [ngModel]="p.role" (ngModelChange)="changeRole(p, $event)">
                        <option value="Player">{{ 'participante.papel.Player' | t }}</option>
                        <option value="Spectator">{{ 'participante.papel.Spectator' | t }}</option>
                      </select>
                      <button nxButton variante="fantasma" tamanho="sm" type="button" (click)="toggleExpanded(p.id)"
                        [attr.aria-expanded]="expanded() === p.id" [attr.aria-controls]="'permissoes-' + p.id">
                        <svg lucideShieldCheck [size]="15" aria-hidden="true"></svg>{{ 'participante.permissoes' | t }}
                      </button>
                      <button nxButton variante="fantasma" tamanho="icone" type="button" (click)="participant(p, 'expulsar')"
                        [attr.aria-label]="'participante.expulsarNome' | t: { nome: p.displayName }" [title]="'participante.expulsar' | t">
                        <svg lucideUserMinus [size]="16"></svg>
                      </button>
                      <button nxButton variante="fantasma" tamanho="icone" type="button" (click)="participant(p, 'bloquear')"
                        [attr.aria-label]="'participante.bloquearNome' | t: { nome: p.displayName }" [title]="'participante.bloquear' | t">
                        <svg lucideBan [size]="16" class="text-danger"></svg>
                      </button>
                    } @else {
                      <nx-badge tom="destaque">{{ 'participante.voce' | t }}</nx-badge>
                    }
                  </div>
                  @if (expanded() === p.id) {
                    <div [id]="'permissoes-' + p.id" class="nx-fade-in mt-3 grid gap-2 rounded-lg border border-line bg-surface-2 p-3 sm:grid-cols-2">
                      @for (perm of permissions; track perm) {
                        <div class="flex items-center justify-between gap-3">
                          <label class="text-sm" [for]="'perm-' + p.id + '-' + perm">
                            {{ i18n.t('permissao.' + perm) }}
                            <span class="block text-xs text-muted">
                              {{ (p.effectivePermissions.includes(perm) ? 'permissao.efetiva.sim' : 'permissao.efetiva.nao') | t }}
                            </span>
                          </label>
                          <select [id]="'perm-' + p.id + '-' + perm" class="nx-input h-8 w-32 py-0 text-sm"
                            [ngModel]="overrideOf(p, perm)" (ngModelChange)="setPermission(p, perm, $event)">
                            <option value="padrao">{{ 'permissao.padrao' | t }}</option>
                            <option value="permitir">{{ 'permissao.permitir' | t }}</option>
                            <option value="negar">{{ 'permissao.negar' | t }}</option>
                          </select>
                        </div>
                      }
                    </div>
                  }
                </li>
              }
            </ul>

            @if (removed().length > 0) {
              <h3 class="nx-eyebrow mb-2 mt-6">{{ 'sala.removidos' | t }}</h3>
              <ul class="divide-y divide-line">
                @for (p of removed(); track p.id) {
                  <li class="flex items-center gap-3 py-2">
                    <p class="min-w-0 flex-1 text-sm">{{ p.displayName }}</p>
                    <nx-badge [tom]="participantStatus[p.status].tone">{{ participantStatus[p.status].key | t }}</nx-badge>
                    @if (p.status === 'Blocked') {
                      <button nxButton variante="fantasma" tamanho="sm" type="button" (click)="participant(p, 'desbloquear')">
                        <svg lucideUserRoundCheck [size]="15" aria-hidden="true"></svg>{{ 'participante.desbloquear' | t }}
                      </button>
                    }
                  </li>
                }
              </ul>
            }
          </nx-panel>

          <nx-panel [titulo]="'sala.configuracoes' | t">
            <nx-room-form [inicial]="r" [rotuloEnviar]="'comum.salvar' | t" [ocupado]="busy()" (salvar)="saveSettings($event)" />
            <form class="mt-6 grid gap-3 border-t border-line pt-5 sm:grid-cols-[1fr_auto] sm:items-end" (ngSubmit)="savePassword()">
              <nx-field [rotulo]="'sala.senha' | t" para="sala-nova-senha" [dica]="(r.hasPassword ? 'sala.senhaAtiva' : 'sala.semSenha') | t">
                <input id="sala-nova-senha" name="novaSenha" type="password" class="nx-input" [(ngModel)]="newPassword" maxlength="128" autocomplete="new-password" />
              </nx-field>
              <div class="flex gap-2">
                <button nxButton type="submit"><svg lucideKeyRound [size]="15" aria-hidden="true"></svg>{{ 'sala.definirSenha' | t }}</button>
                @if (r.hasPassword) {
                  <button nxButton variante="fantasma" type="button" (click)="clearPassword()">{{ 'sala.removerSenha' | t }}</button>
                }
              </div>
            </form>
          </nx-panel>
        </div>

        <nx-panel class="self-start xl:sticky xl:top-24" [titulo]="'convite.titulo' | t" [sobrelinha]="'convite.sobrelinha' | t">
          <div class="rounded-lg border border-line bg-surface-2 p-4 text-center">
            <p class="nx-eyebrow">{{ 'convite.codigo' | t }}</p>
            <p class="nx-code mt-1 text-3xl text-accent" aria-live="polite">{{ r.accessCode }}</p>
            <div class="mt-3 flex justify-center gap-2">
              <button nxButton tamanho="sm" type="button" (click)="copy(r.accessCode)"><svg lucideCopy [size]="14" aria-hidden="true"></svg>{{ 'comum.copiar' | t }}</button>
              <button nxButton variante="fantasma" tamanho="sm" type="button" (click)="regenerate()"><svg lucideRefreshCw [size]="14" aria-hidden="true"></svg>{{ 'convite.regenerar' | t }}</button>
            </div>
          </div>

          @if (invite(); as inv) {
            @if (!inv.listeningOnLan) {
              <p class="mt-4 rounded-lg border border-warning/40 bg-warning/10 p-3 text-sm text-warning" role="note">{{ 'convite.semRede' | t }}</p>
            }
            <div class="mt-4" role="radiogroup" [attr.aria-label]="'convite.enderecos' | t">
              @for (link of inv.links; track link.url) {
                <button type="button" role="radio" [attr.aria-checked]="selectedLink() === link.url" (click)="selectedLink.set(link.url)"
                  class="mb-2 w-full rounded-lg border px-3 py-2 text-left transition-colors"
                  [class]="selectedLink() === link.url ? 'border-accent bg-accent-soft' : 'border-line hover:border-line-strong'">
                  <span class="block text-sm font-medium">{{ link.label }}</span>
                  <span class="block truncate text-xs text-muted">{{ link.url }}</span>
                </button>
              }
            </div>
            @if (activeLink(); as link) {
              <div class="mx-auto mt-3 aspect-square w-48">
                <nx-qr-image [svg]="link.qrSvg" [alt]="'convite.qrAlt' | t: { url: link.url }" />
              </div>
              <button nxButton class="mt-3 w-full" type="button" (click)="copy(link.url)">
                <svg lucideCopy [size]="14" aria-hidden="true"></svg>{{ 'convite.copiarLink' | t }}
              </button>
              @if (link.kind === 'local') {
                <p class="mt-2 text-xs text-muted">{{ 'convite.localDica' | t }}</p>
              }
            }
            <p class="mt-4 text-xs text-muted">{{ 'convite.remotoDica' | t }}</p>
          }
        </nx-panel>
      </div>
    } @else if (error()) {
      <p class="text-danger" role="alert">{{ error() }}</p>
    } @else {
      <div class="nx-skeleton h-72"></div>
    }
  `,
})
export class RoomConsolePage {
  readonly id = input.required<string>();
  protected readonly i18n = inject(I18n);
  private readonly api = inject(Api);
  private readonly session = inject(SessionStore);
  private readonly toast = inject(ToastService);
  private readonly confirm = inject(Confirm);

  protected readonly room = signal<RoomAdmin | null>(null);
  private readonly presence = new PresenceOverlay();
  protected readonly invite = signal<RoomInvite | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly expanded = signal<string | null>(null);
  protected readonly selectedLink = signal<string | null>(null);
  protected newPassword = '';
  protected channel: RealtimeChannel | null = null;

  protected readonly roomStatus = ROOM_STATUS;
  protected readonly participantStatus = PARTICIPANT_STATUS;
  protected readonly role = ROLE;
  protected readonly permissions = ASSIGNABLE_PERMISSIONS;

  protected readonly pending = computed(() => this.room()?.participants.filter((p) => p.status === 'Pending') ?? []);
  protected readonly approved = computed(() => this.room()?.participants.filter((p) => p.status === 'Approved') ?? []);
  protected readonly removed = computed(
    () => this.room()?.participants.filter((p) => p.status !== 'Approved' && p.status !== 'Pending') ?? [],
  );
  protected readonly approvedPlayers = computed(() => this.approved().filter((p) => p.role === 'Player').length);
  protected readonly activeLink = computed(() => {
    const links = this.invite()?.links ?? [];
    return links.find((l) => l.url === this.selectedLink()) ?? links[0] ?? null;
  });

  constructor() {
    effect(() => void this.open(this.id()));
    inject(DestroyRef).onDestroy(() => void this.channel?.stop());
  }

  protected async roomCommand(command: 'pausar' | 'retomar'): Promise<void> {
    await this.mutate(() => this.api.roomCommand(this.id(), command, this.room()?.version));
  }

  protected async closeRoom(): Promise<void> {
    const ok = await this.confirm.ask({
      title: this.i18n.t('sala.encerrarTitulo'),
      message: this.i18n.t('sala.encerrarMensagem'),
      confirmLabel: this.i18n.t('sala.encerrar'),
      danger: true,
    });
    if (ok) {
      await this.mutate(() => this.api.roomCommand(this.id(), 'encerrar', this.room()?.version));
    }
  }

  protected async regenerate(): Promise<void> {
    const ok = await this.confirm.ask({
      title: this.i18n.t('convite.regenerarTitulo'),
      message: this.i18n.t('convite.regenerarMensagem'),
      confirmLabel: this.i18n.t('convite.regenerar'),
    });
    if (ok) {
      await this.mutate(() => this.api.roomCommand(this.id(), 'codigo'));
      await this.loadInvite();
    }
  }

  protected async participant(p: ParticipantAdmin, command: ParticipantCommand): Promise<void> {
    if (command === 'expulsar' || command === 'bloquear') {
      const ok = await this.confirm.ask({
        title: this.i18n.t(command === 'expulsar' ? 'participante.expulsarTitulo' : 'participante.bloquearTitulo', { nome: p.displayName }),
        message: this.i18n.t(command === 'expulsar' ? 'participante.expulsarMensagem' : 'participante.bloquearMensagem'),
        confirmLabel: this.i18n.t(command === 'expulsar' ? 'participante.expulsar' : 'participante.bloquear'),
        danger: true,
      });
      if (!ok) {
        return;
      }
    }
    await this.mutate(() => this.api.participantCommand(this.id(), p.id, command));
  }

  protected async changeRole(p: ParticipantAdmin, role: 'Player' | 'Spectator'): Promise<void> {
    await this.mutate(() => this.api.changeRole(this.id(), p.id, role));
  }

  protected overrideOf(p: ParticipantAdmin, permission: string): 'padrao' | 'permitir' | 'negar' {
    const value = p.permissionOverrides[permission];
    return value === undefined ? 'padrao' : value ? 'permitir' : 'negar';
  }

  protected async setPermission(p: ParticipantAdmin, permission: string, choice: 'padrao' | 'permitir' | 'negar'): Promise<void> {
    const allowed = choice === 'padrao' ? null : choice === 'permitir';
    await this.mutate(() => this.api.setPermission(this.id(), p.id, permission, allowed));
  }

  protected toggleExpanded(id: string): void {
    this.expanded.update((current) => (current === id ? null : id));
  }

  protected async saveSettings(body: CreateRoom): Promise<void> {
    await this.mutate(() => this.api.updateRoom(this.id(), { ...body, expectedVersion: this.room()?.version }));
    this.toast.show(this.i18n.t('sala.configuracoesSalvas'), 'sucesso');
  }

  protected async savePassword(): Promise<void> {
    if (!this.newPassword) {
      return;
    }
    await this.mutate(() => this.api.setRoomPassword(this.id(), this.newPassword));
    this.newPassword = '';
    this.toast.show(this.i18n.t('sala.senhaDefinida'), 'sucesso');
  }

  protected async clearPassword(): Promise<void> {
    await this.mutate(() => this.api.setRoomPassword(this.id(), null));
  }

  protected async copy(text: string): Promise<void> {
    try {
      await navigator.clipboard.writeText(text);
      this.toast.show(this.i18n.t('comum.copiado'), 'sucesso', 2000);
    } catch {
      this.toast.show(text, 'info', 8000);
    }
  }

  private async mutate(action: () => Promise<RoomAdmin>): Promise<void> {
    this.busy.set(true);
    try {
      this.setRoom(await action());
    } catch (e) {
      const error = ApiError.from(e);
      this.toast.show(error.code === 'conflito_de_versao' ? this.i18n.t('comum.conflito') : error.message, 'erro');
      await this.reload();
    } finally {
      this.busy.set(false);
    }
  }

  private async open(roomId: string): Promise<void> {
    await this.channel?.stop();
    this.presence.reset();
    await this.reload();
    await this.loadInvite();

    const channel = new RealtimeChannel(() => this.session.roomToken(roomId));
    channel.on<RoomAdmin>('salaAdministrativaAtualizada', (room) => {
      if (room.id === roomId && room.version >= (this.room()?.version ?? 0)) {
        this.setRoom(room);
      }
    });
    channel.on<{ participantId: string; online: boolean }>('presencaAlterada', (msg) => {
      this.presence.record(msg.participantId, msg.online);
      const current = this.room();
      if (current) {
        this.setRoom(current);
      }
    });
    channel.on<{ displayName: string }>('pedidoDeEntrada', (msg) =>
      this.toast.show(this.i18n.t('sala.novoPedido', { nome: msg.displayName }), 'info'),
    );
    channel.onReconnected(() => {
      this.presence.reset();
      void this.reload();
    });
    this.channel = channel;
    await channel.start();
  }

  private setRoom(room: RoomAdmin): void {
    this.room.set({ ...room, participants: this.presence.apply(room.participants, (p) => p.id) });
  }

  private async reload(): Promise<void> {
    try {
      this.setRoom(await this.api.room(this.id()));
      this.error.set(null);
    } catch (e) {
      this.error.set(ApiError.from(e).message);
    }
  }

  private async loadInvite(): Promise<void> {
    try {
      const invite = await this.api.invite(this.id());
      this.invite.set(invite);
      const preferred = invite.links.find((l) => l.kind === 'lan' || l.kind === 'tailscale') ?? invite.links[0];
      this.selectedLink.set(preferred?.url ?? null);
    } catch (e) {
      this.toast.show(ApiError.from(e).message, 'erro');
    }
  }
}
