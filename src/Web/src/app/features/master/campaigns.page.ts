import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { LucideArchive, LucideArchiveRestore, LucideCopy, LucideDoorOpen, LucidePlus, LucideSwords } from '@lucide/angular';
import { Api, ApiError } from '../../core/api/api.service';
import { CampaignSummary, SaveCampaign } from '../../core/api/models';
import { ToastService } from '../../core/feedback/toast.service';
import { I18n, TranslatePipe } from '../../core/i18n/i18n.service';
import { NxBadge } from '../../ui/badge';
import { NxButton } from '../../ui/button';
import { Confirm } from '../../ui/confirm-dialog';
import { NxEmptyState } from '../../ui/empty-state';
import { NxPanel } from '../../ui/panel';
import { NxSwitch } from '../../ui/switch';
import { CampaignForm } from './campaign-form';

@Component({
  selector: 'nx-campaigns-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink, NxButton, NxPanel, NxBadge, NxEmptyState, NxSwitch, CampaignForm, TranslatePipe,
    LucidePlus, LucideSwords, LucideCopy, LucideArchive, LucideArchiveRestore, LucideDoorOpen,
  ],
  template: `
    <div class="flex flex-wrap items-end justify-between gap-4">
      <div>
        <p class="nx-eyebrow">{{ 'campanhas.sobrelinha' | t }}</p>
        <h1 class="nx-title mt-1 text-4xl sm:text-5xl">{{ 'campanhas.titulo' | t }}</h1>
      </div>
      <div class="flex items-center gap-4">
        <nx-switch id="mostrar-arquivadas" [rotulo]="'campanhas.mostrarArquivadas' | t" [ligado]="showArchived()" (ligadoChange)="toggleArchived($event)" />
        <button nxButton variante="primario" type="button" (click)="creating.set(!creating())" [attr.aria-expanded]="creating()">
          <svg lucidePlus [size]="16" aria-hidden="true"></svg> {{ 'campanhas.nova' | t }}
        </button>
      </div>
    </div>

    @if (creating()) {
      <nx-panel class="nx-fade-in mt-6" [titulo]="'campanhas.nova' | t" [sobrelinha]="'campanhas.novaSobrelinha' | t">
        <nx-campaign-form [rotuloEnviar]="'campanhas.criar' | t" [ocupado]="busy()" (salvar)="create($event)">
          <button nxButton variante="fantasma" type="button" (click)="creating.set(false)">{{ 'comum.cancelar' | t }}</button>
        </nx-campaign-form>
      </nx-panel>
    }

    <section class="mt-8" [attr.aria-busy]="loading()">
      @if (loading()) {
        <div class="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
          @for (i of [1, 2, 3]; track i) { <div class="nx-skeleton h-64"></div> }
        </div>
      } @else if (campaigns().length === 0) {
        <nx-empty-state [titulo]="'campanhas.vazioTitulo' | t" [descricao]="'campanhas.vazioDescricao' | t">
          <svg icone lucideSwords [size]="36" [strokeWidth]="1.25"></svg>
          <button nxButton variante="primario" type="button" (click)="creating.set(true)">{{ 'campanhas.nova' | t }}</button>
        </nx-empty-state>
      } @else {
        <ul class="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
          @for (c of campaigns(); track c.id) {
            <li class="nx-panel group flex flex-col overflow-hidden transition-colors hover:border-line-strong">
              <a [routerLink]="['/mestre/campanhas', c.id]" class="block">
                <div class="relative h-36 overflow-hidden bg-surface-2">
                  @if (c.hasCover) {
                    <img [src]="api.coverUrl(c.id, c.version)" alt="" class="h-full w-full object-cover transition-transform duration-500 group-hover:scale-[1.03]" />
                  } @else {
                    <div class="flex h-full items-center justify-center text-line-strong" aria-hidden="true">
                      <svg lucideSwords [size]="44" [strokeWidth]="1"></svg>
                    </div>
                  }
                  @if (c.status === 'Archived') {
                    <nx-badge tom="alerta" class="absolute left-3 top-3 bg-bg/80">{{ 'campanhas.arquivada' | t }}</nx-badge>
                  }
                </div>
                <div class="px-5 pt-4">
                  <h2 class="nx-title text-2xl text-ink group-hover:text-accent">{{ c.name }}</h2>
                  <p class="mt-1 text-sm text-muted">
                    {{ c.gameSystem || ('campanha.semSistema' | t) }}@if (c.setting) { · {{ c.setting }} }
                  </p>
                </div>
              </a>
              <div class="mt-auto flex items-center justify-between gap-2 px-5 pb-4 pt-3">
                <span class="inline-flex items-center gap-1.5 text-xs text-muted">
                  <svg lucideDoorOpen [size]="14" aria-hidden="true"></svg>
                  {{ 'campanhas.salas' | t: { n: c.roomCount } }} · {{ i18n.date(c.updatedAt) }}
                </span>
                <span class="flex gap-1">
                  <button nxButton variante="fantasma" tamanho="icone" type="button" (click)="duplicate(c)"
                    [attr.aria-label]="'campanhas.duplicar' | t: { nome: c.name }" [title]="'campanhas.duplicarCurto' | t">
                    <svg lucideCopy [size]="16"></svg>
                  </button>
                  @if (c.status === 'Active') {
                    <button nxButton variante="fantasma" tamanho="icone" type="button" (click)="archive(c)"
                      [attr.aria-label]="'campanhas.arquivar' | t: { nome: c.name }" [title]="'campanhas.arquivarCurto' | t">
                      <svg lucideArchive [size]="16"></svg>
                    </button>
                  } @else {
                    <button nxButton variante="fantasma" tamanho="icone" type="button" (click)="restore(c)"
                      [attr.aria-label]="'campanhas.restaurar' | t: { nome: c.name }" [title]="'campanhas.restaurarCurto' | t">
                      <svg lucideArchiveRestore [size]="16"></svg>
                    </button>
                  }
                </span>
              </div>
            </li>
          }
        </ul>
      }
    </section>
  `,
})
export class CampaignsPage {
  protected readonly api = inject(Api);
  protected readonly i18n = inject(I18n);
  private readonly toast = inject(ToastService);
  private readonly confirm = inject(Confirm);
  private readonly router = inject(Router);

  protected readonly campaigns = signal<CampaignSummary[]>([]);
  protected readonly loading = signal(true);
  protected readonly busy = signal(false);
  protected readonly creating = signal(false);
  protected readonly showArchived = signal(false);

  constructor() {
    void this.reload();
  }

  protected toggleArchived(value: boolean): void {
    this.showArchived.set(value);
    void this.reload();
  }

  protected async create(body: SaveCampaign): Promise<void> {
    this.busy.set(true);
    try {
      const created = await this.api.createCampaign(body);
      this.toast.show(this.i18n.t('campanhas.criada', { nome: created.name }), 'sucesso');
      await this.router.navigate(['/mestre/campanhas', created.id]);
    } catch (e) {
      this.toast.show(ApiError.from(e).message, 'erro');
    } finally {
      this.busy.set(false);
    }
  }

  protected async duplicate(c: CampaignSummary): Promise<void> {
    await this.run(() => this.api.duplicateCampaign(c.id, null), 'campanhas.duplicada');
  }

  protected async archive(c: CampaignSummary): Promise<void> {
    const ok = await this.confirm.ask({
      title: this.i18n.t('campanhas.arquivarTitulo'),
      message: this.i18n.t('campanhas.arquivarMensagem', { nome: c.name }),
      confirmLabel: this.i18n.t('campanhas.arquivarCurto'),
    });
    if (ok) {
      await this.run(() => this.api.archiveCampaign(c.id), 'campanhas.arquivadaAviso');
    }
  }

  protected async restore(c: CampaignSummary): Promise<void> {
    await this.run(() => this.api.restoreCampaign(c.id), 'campanhas.restaurada');
  }

  private async run(action: () => Promise<unknown>, successKey: 'campanhas.duplicada' | 'campanhas.arquivadaAviso' | 'campanhas.restaurada'): Promise<void> {
    try {
      await action();
      this.toast.show(this.i18n.t(successKey), 'sucesso');
      await this.reload();
    } catch (e) {
      this.toast.show(ApiError.from(e).message, 'erro');
    }
  }

  private async reload(): Promise<void> {
    try {
      this.campaigns.set(await this.api.campaigns(this.showArchived()));
    } catch (e) {
      this.toast.show(ApiError.from(e).message, 'erro');
    } finally {
      this.loading.set(false);
    }
  }
}
