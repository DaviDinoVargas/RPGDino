import { ChangeDetectionStrategy, Component, effect, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { LucideArrowLeft, LucideImageUp, LucidePencil, LucidePlus } from '@lucide/angular';
import { Api, ApiError } from '../../core/api/api.service';
import { CampaignDashboard, CreateRoom, SaveCampaign } from '../../core/api/models';
import { ToastService } from '../../core/feedback/toast.service';
import { I18n, TranslatePipe } from '../../core/i18n/i18n.service';
import { NxBadge } from '../../ui/badge';
import { NxButton } from '../../ui/button';
import { NxEmptyState } from '../../ui/empty-state';
import { NxPanel } from '../../ui/panel';
import { NxTomo } from '../../ui/tomo';
import { CampaignForm } from './campaign-form';
import { RoomForm } from './room-form';
import { ROOM_STATUS } from './status-labels';

@Component({
  selector: 'nx-campaign-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink, NxPanel, NxButton, NxBadge, NxEmptyState, NxTomo, CampaignForm, RoomForm, TranslatePipe,
    LucideArrowLeft, LucidePencil, LucideImageUp, LucidePlus,
  ],
  template: `
    <a routerLink="/mestre" class="inline-flex items-center gap-1 text-sm text-muted hover:text-accent">
      <svg lucideArrowLeft [size]="15" aria-hidden="true"></svg> {{ 'nav.campanhas' | t }}
    </a>

    @if (data(); as d) {
      <header class="mt-5 grid gap-x-10 gap-y-6 border-b border-line pb-8 sm:grid-cols-[11.5rem_minmax(0,1fr)]">
        <div class="w-44 sm:w-auto">
          <nx-tomo [id]="d.campaign.id" [nome]="d.campaign.name" [sistema]="d.campaign.gameSystem"
            [capa]="d.campaign.hasCover ? api.coverUrl(d.campaign.id, d.campaign.version) : null" [arquivada]="d.campaign.status === 'Archived'" />
          <label class="mt-2.5 flex cursor-pointer items-center justify-center gap-1.5 rounded-[3px] py-1 text-sm text-muted hover:bg-surface hover:text-accent focus-within:text-accent">
            <svg lucideImageUp [size]="15" aria-hidden="true"></svg>
            {{ 'campanha.trocarCapa' | t }}
            <input type="file" accept="image/png,image/jpeg,image/webp" class="sr-only" (change)="uploadCover($event)" />
          </label>
        </div>

        <div class="min-w-0 self-end">
          @if (d.campaign.status === 'Archived') {
            <nx-badge tom="alerta" class="mb-3">{{ 'campanhas.arquivada' | t }}</nx-badge>
          }
          <h1 class="nx-title text-[2.6rem] leading-none sm:text-[3.4rem]">{{ d.campaign.name }}</h1>
          @if (d.campaign.description) {
            <p class="mt-4 max-w-2xl text-[1.05rem] text-muted">{{ d.campaign.description }}</p>
          }
          <dl class="mt-6 flex flex-wrap gap-x-10 gap-y-3">
            <div>
              <dt class="nx-sc text-xs">{{ 'campanha.sistema' | t }}</dt>
              <dd>{{ d.campaign.gameSystem || ('campanha.semSistema' | t) }}</dd>
            </div>
            @if (d.campaign.setting) {
              <div>
                <dt class="nx-sc text-xs">{{ 'campanha.ambientacao' | t }}</dt>
                <dd>{{ d.campaign.setting }}</dd>
              </div>
            }
            <div>
              <dt class="nx-sc text-xs">{{ 'campanha.criadaEm' | t }}</dt>
              <dd>{{ i18n.day(d.campaign.createdAt) }}</dd>
            </div>
          </dl>
          <div class="mt-6">
            <button nxButton variante="secundario" tamanho="sm" type="button" (click)="editing.set(!editing())" [attr.aria-expanded]="editing()">
              <svg lucidePencil [size]="14" aria-hidden="true"></svg> {{ 'campanha.editar' | t }}
            </button>
          </div>
        </div>
      </header>

      @if (editing()) {
        <nx-panel class="nx-fade-in mt-6 max-w-3xl" [titulo]="'campanha.editar' | t">
          <nx-campaign-form [inicial]="d.campaign" [completo]="true" [rotuloEnviar]="'comum.salvar' | t" [ocupado]="busy()" (salvar)="save($event)">
            <button nxButton variante="fantasma" type="button" (click)="editing.set(false)">{{ 'comum.cancelar' | t }}</button>
          </nx-campaign-form>
        </nx-panel>
      }

      <div class="mt-10 grid gap-x-12 gap-y-10 lg:grid-cols-[minmax(0,1fr)_18rem]">
        <section [attr.aria-labelledby]="'salas-titulo'">
          <div class="flex items-center gap-4">
            <h2 id="salas-titulo" class="nx-title nx-rule-head flex-1 text-2xl">{{ 'campanha.salas' | t }}</h2>
            <button nxButton variante="primario" tamanho="sm" type="button" (click)="creatingRoom.set(!creatingRoom())"
              [disabled]="d.campaign.status === 'Archived'" [attr.aria-expanded]="creatingRoom()">
              <svg lucidePlus [size]="15" aria-hidden="true"></svg> {{ 'sala.nova' | t }}
            </button>
          </div>

          @if (creatingRoom()) {
            <div class="nx-fade-in nx-panel mt-4 p-5">
              <nx-room-form [rotuloEnviar]="'sala.criar' | t" [ocupado]="busy()" (salvar)="createRoom($event)">
                <button nxButton variante="fantasma" type="button" (click)="creatingRoom.set(false)">{{ 'comum.cancelar' | t }}</button>
              </nx-room-form>
            </div>
          }

          @if (d.rooms.length === 0) {
            @if (!creatingRoom()) {
              <nx-empty-state class="mt-4" [titulo]="'campanha.semSalas' | t" [descricao]="'campanha.semSalasDescricao' | t" />
            }
          } @else {
            <ul class="mt-3 border-b border-line">
              @for (r of d.rooms; track r.id) {
                <li class="border-t border-line first:border-t-0">
                  <a [routerLink]="['/mestre/salas', r.id]"
                    class="group grid grid-cols-[minmax(0,1fr)_auto] items-center gap-x-6 gap-y-1 px-1 py-3.5 hover:bg-surface sm:grid-cols-[minmax(0,1fr)_6.5rem_6rem_auto]">
                    <span class="flex min-w-0 items-center gap-2">
                      <span class="truncate text-[1.05rem] font-medium group-hover:text-accent">{{ r.name }}</span>
                      @if (r.pendingRequests > 0) {
                        <nx-badge tom="destaque">{{ i18n.count('sala.pedidos', r.pendingRequests) }}</nx-badge>
                      }
                    </span>
                    <span class="nx-code hidden text-sm text-muted sm:block">{{ r.accessCode }}</span>
                    <span class="hidden text-sm text-muted sm:block">{{ 'sala.jogadores' | t: { n: r.approvedPlayers, max: r.maxPlayers } }}</span>
                    <nx-badge class="justify-self-end" [tom]="roomStatus[r.status].tone">{{ roomStatus[r.status].key | t }}</nx-badge>
                  </a>
                </li>
              }
            </ul>
          }
        </section>

        <aside [attr.aria-labelledby]="'diario-titulo'">
          <h2 id="diario-titulo" class="nx-title nx-rule-head text-2xl">{{ 'campanha.atividade' | t }}</h2>
          @if (d.recentActivity.length === 0) {
            <p class="mt-3 text-sm text-muted">{{ 'campanha.semAtividade' | t }}</p>
          } @else {
            <ol class="mt-3 text-[0.95rem]">
              @for (a of d.recentActivity; track $index) {
                <li class="grid grid-cols-[3.4rem_minmax(0,1fr)] gap-3 border-b border-line/70 py-2 last:border-b-0">
                  <time class="nx-num pt-0.5 text-muted" [attr.datetime]="a.occurredAt" [title]="i18n.date(a.occurredAt)">{{ i18n.stamp(a.occurredAt) }}</time>
                  <span>{{ i18n.t('acao.' + a.action) }}</span>
                </li>
              }
            </ol>
          }
        </aside>
      </div>
    } @else if (error()) {
      <nx-empty-state class="mt-6" [titulo]="'campanha.naoEncontrada' | t" [descricao]="error()!" />
    } @else {
      <div class="mt-5 grid gap-10 sm:grid-cols-[11.5rem_1fr]">
        <div class="nx-skeleton aspect-[3/4]"></div>
        <div class="nx-skeleton h-24 self-end"></div>
      </div>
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
