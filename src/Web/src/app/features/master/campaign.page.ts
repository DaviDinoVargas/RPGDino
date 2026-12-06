import { ChangeDetectionStrategy, Component, effect, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { LucideArrowLeft, LucideChevronRight, LucideDoorOpen, LucideImageUp, LucidePencil, LucidePlus, LucideUsers } from '@lucide/angular';
import { Api, ApiError } from '../../core/api/api.service';
import { CampaignDashboard, CreateRoom, SaveCampaign } from '../../core/api/models';
import { ToastService } from '../../core/feedback/toast.service';
import { I18n, TranslatePipe } from '../../core/i18n/i18n.service';
import { NxBadge } from '../../ui/badge';
import { NxButton } from '../../ui/button';
import { NxEmptyState } from '../../ui/empty-state';
import { NxPanel } from '../../ui/panel';
import { CampaignForm } from './campaign-form';
import { RoomForm } from './room-form';
import { ROOM_STATUS } from './status-labels';

@Component({
  selector: 'nx-campaign-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink, NxPanel, NxButton, NxBadge, NxEmptyState, CampaignForm, RoomForm, TranslatePipe,
    LucideArrowLeft, LucidePencil, LucideImageUp, LucidePlus, LucideDoorOpen, LucideUsers, LucideChevronRight,
  ],
  template: `
    <a routerLink="/mestre" class="inline-flex items-center gap-1.5 text-sm text-muted hover:text-accent">
      <svg lucideArrowLeft [size]="16" aria-hidden="true"></svg> {{ 'nav.campanhas' | t }}
    </a>

    @if (data(); as d) {
      <section class="nx-panel relative mt-4 overflow-hidden">
        <div class="relative h-48 bg-surface-2 sm:h-60">
          @if (d.campaign.hasCover) {
            <img [src]="api.coverUrl(d.campaign.id, d.campaign.version)" alt="" class="h-full w-full object-cover" />
          }
          <div class="absolute inset-0 bg-gradient-to-t from-surface via-surface/40 to-transparent"></div>
          <label class="absolute right-4 top-4 inline-flex cursor-pointer items-center gap-2 rounded-lg border border-line-strong bg-bg/80 px-3 py-1.5 text-sm text-ink backdrop-blur hover:border-accent">
            <svg lucideImageUp [size]="16" aria-hidden="true"></svg>
            {{ 'campanha.trocarCapa' | t }}
            <input type="file" accept="image/png,image/jpeg,image/webp" class="sr-only" (change)="uploadCover($event)" />
          </label>
        </div>
        <div class="relative -mt-16 px-6 pb-6">
          <p class="nx-eyebrow">{{ d.campaign.gameSystem || ('campanha.semSistema' | t) }}@if (d.campaign.setting) { · {{ d.campaign.setting }} }</p>
          <div class="mt-1 flex flex-wrap items-end justify-between gap-4">
            <h1 class="nx-title text-4xl sm:text-5xl">{{ d.campaign.name }}</h1>
            <button nxButton variante="secundario" type="button" (click)="editing.set(!editing())" [attr.aria-expanded]="editing()">
              <svg lucidePencil [size]="16" aria-hidden="true"></svg> {{ 'campanha.editar' | t }}
            </button>
          </div>
          @if (d.campaign.description) {
            <p class="mt-3 max-w-3xl text-muted">{{ d.campaign.description }}</p>
          }
        </div>
      </section>

      @if (editing()) {
        <nx-panel class="nx-fade-in mt-6" [titulo]="'campanha.editar' | t">
          <nx-campaign-form [inicial]="d.campaign" [completo]="true" [rotuloEnviar]="'comum.salvar' | t" [ocupado]="busy()" (salvar)="save($event)">
            <button nxButton variante="fantasma" type="button" (click)="editing.set(false)">{{ 'comum.cancelar' | t }}</button>
          </nx-campaign-form>
        </nx-panel>
      }

      <div class="mt-6 grid gap-6 lg:grid-cols-[1fr_22rem]">
        <nx-panel [titulo]="'campanha.salas' | t" [sobrelinha]="'campanha.salasSobrelinha' | t">
          <button acoes nxButton variante="primario" tamanho="sm" type="button" (click)="creatingRoom.set(!creatingRoom())"
            [disabled]="d.campaign.status === 'Archived'" [attr.aria-expanded]="creatingRoom()">
            <svg lucidePlus [size]="16" aria-hidden="true"></svg> {{ 'sala.nova' | t }}
          </button>

          @if (creatingRoom()) {
            <div class="nx-fade-in mb-5 rounded-lg border border-line bg-surface-2 p-4">
              <nx-room-form [rotuloEnviar]="'sala.criar' | t" [ocupado]="busy()" (salvar)="createRoom($event)">
                <button nxButton variante="fantasma" type="button" (click)="creatingRoom.set(false)">{{ 'comum.cancelar' | t }}</button>
              </nx-room-form>
            </div>
          }

          @if (d.rooms.length === 0) {
            <nx-empty-state [titulo]="'campanha.semSalas' | t" [descricao]="'campanha.semSalasDescricao' | t">
              <svg icone lucideDoorOpen [size]="32" [strokeWidth]="1.25"></svg>
            </nx-empty-state>
          } @else {
            <ul class="divide-y divide-line">
              @for (r of d.rooms; track r.id) {
                <li>
                  <a [routerLink]="['/mestre/salas', r.id]" class="group flex items-center gap-4 rounded-lg px-2 py-3 hover:bg-surface-2">
                    <div class="min-w-0 flex-1">
                      <p class="flex flex-wrap items-center gap-2">
                        <span class="font-medium group-hover:text-accent">{{ r.name }}</span>
                        <nx-badge [tom]="roomStatus[r.status].tone">{{ roomStatus[r.status].key | t }}</nx-badge>
                        @if (r.pendingRequests > 0) {
                          <nx-badge tom="destaque">{{ 'sala.pedidos' | t: { n: r.pendingRequests } }}</nx-badge>
                        }
                      </p>
                      <p class="mt-1 text-sm text-muted">
                        <span class="nx-code">{{ r.accessCode }}</span> ·
                        <svg lucideUsers [size]="13" class="inline align-[-2px]" aria-hidden="true"></svg>
                        {{ 'sala.jogadores' | t: { n: r.approvedPlayers, max: r.maxPlayers } }}
                      </p>
                    </div>
                    <svg lucideChevronRight [size]="18" class="text-muted group-hover:text-accent" aria-hidden="true"></svg>
                  </a>
                </li>
              }
            </ul>
          }
        </nx-panel>

        <nx-panel [titulo]="'campanha.atividade' | t">
          @if (d.recentActivity.length === 0) {
            <p class="text-sm text-muted">{{ 'campanha.semAtividade' | t }}</p>
          } @else {
            <ol class="space-y-3">
              @for (a of d.recentActivity; track $index) {
                <li class="border-l-2 border-line pl-3">
                  <p class="text-sm">{{ i18n.t('acao.' + a.action) }}</p>
                  <p class="text-xs text-muted">{{ i18n.date(a.occurredAt) }}</p>
                </li>
              }
            </ol>
          }
        </nx-panel>
      </div>
    } @else if (error()) {
      <nx-empty-state class="mt-6" [titulo]="'campanha.naoEncontrada' | t" [descricao]="error()!" />
    } @else {
      <div class="nx-skeleton mt-4 h-60"></div>
    }
  `,
})
export class CampaignPage {
  readonly id = input.required<string>();
  protected readonly api = inject(Api);
  protected readonly i18n = inject(I18n);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  protected readonly data = signal<CampaignDashboard | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly editing = signal(false);
  protected readonly creatingRoom = signal(false);
  protected readonly busy = signal(false);
  protected readonly roomStatus = ROOM_STATUS;

  constructor() {
    effect(() => void this.load(this.id()));
  }

  protected async save(body: SaveCampaign): Promise<void> {
    await this.mutate(async () => {
      await this.api.updateCampaign(this.id(), body);
      this.editing.set(false);
      this.toast.show(this.i18n.t('campanha.salva'), 'sucesso');
    });
  }

  protected async uploadCover(event: Event): Promise<void> {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) {
      return;
    }
    if (file.size > 5 * 1024 * 1024) {
      this.toast.show(this.i18n.t('campanha.capaGrande'), 'erro');
      return;
    }
    await this.mutate(async () => {
      await this.api.uploadCover(this.id(), file);
      this.toast.show(this.i18n.t('campanha.capaAtualizada'), 'sucesso');
    });
  }

  protected async createRoom(body: CreateRoom): Promise<void> {
    await this.mutate(async () => {
      const room = await this.api.createRoom(this.id(), body);
      await this.router.navigate(['/mestre/salas', room.id]);
    });
  }

  private async mutate(action: () => Promise<void>): Promise<void> {
    this.busy.set(true);
    try {
      await action();
      await this.load(this.id());
    } catch (e) {
      this.toast.show(ApiError.from(e).message, 'erro');
    } finally {
      this.busy.set(false);
    }
  }

  private async load(id: string): Promise<void> {
    try {
      this.data.set(await this.api.dashboard(id));
      this.error.set(null);
    } catch (e) {
      this.error.set(ApiError.from(e).message);
    }
  }
}
