import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { LucideArchive, LucideArchiveRestore, LucideCopy, LucidePlus } from '@lucide/angular';
import { Api, ApiError } from '../../core/api/api.service';
import { CampaignSummary, SaveCampaign } from '../../core/api/models';
import { ToastService } from '../../core/feedback/toast.service';
import { I18n, TranslatePipe } from '../../core/i18n/i18n.service';
import { NxBadge } from '../../ui/badge';
import { NxButton } from '../../ui/button';
import { Confirm } from '../../ui/confirm-dialog';
import { NxPageHeader } from '../../ui/page-header';
import { NxPanel } from '../../ui/panel';
import { NxSwitch } from '../../ui/switch';
import { NxTomo } from '../../ui/tomo';
import { CampaignForm } from './campaign-form';

@Component({
  selector: 'nx-campaigns-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink, NxButton, NxPanel, NxPageHeader, NxBadge, NxSwitch, NxTomo, CampaignForm, TranslatePipe,
    LucidePlus, LucideCopy, LucideArchive, LucideArchiveRestore,
  ],
  template: `
    <nx-page-header [titulo]="'campanhas.titulo' | t">
      <nx-switch id="mostrar-arquivadas" [rotulo]="'campanhas.mostrarArquivadas' | t" [ligado]="showArchived()" (ligadoChange)="toggleArchived($event)" />
      <button nxButton variante="primario" type="button" (click)="creating.set(!creating())" [attr.aria-expanded]="creating()">
        <svg lucidePlus [size]="16" aria-hidden="true"></svg> {{ 'campanhas.nova' | t }}
      </button>
    </nx-page-header>

    @if (creating()) {
      <nx-panel class="nx-fade-in mt-6 max-w-3xl" [titulo]="'campanhas.nova' | t">
        <nx-campaign-form [rotuloEnviar]="'campanhas.criar' | t" [ocupado]="busy()" (salvar)="create($event)">
          <button nxButton variante="fantasma" type="button" (click)="creating.set(false)">{{ 'comum.cancelar' | t }}</button>
        </nx-campaign-form>
      </nx-panel>
    }

    <section class="mt-8" [attr.aria-busy]="loading()" [attr.aria-label]="'campanhas.titulo' | t">
      @if (loading()) {
        <div class="grid grid-cols-[repeat(auto-fill,minmax(11.5rem,1fr))] gap-x-6 gap-y-9">
          @for (i of [1, 2, 3, 4]; track i) { <div class="nx-skeleton aspect-[3/4]"></div> }
        </div>
      } @else {
        @if (campaigns().length === 0 && !showArchived()) {
          <p class="mb-6 max-w-xl text-muted">{{ 'campanhas.vazioDescricao' | t }}</p>
        }
        <ul class="grid grid-cols-[repeat(auto-fill,minmax(11.5rem,1fr))] gap-x-6 gap-y-9">
          @if (!showArchived()) {
            <li>
              <button type="button" (click)="creating.set(true)"
                class="flex aspect-[3/4] w-full flex-col items-center justify-center gap-2 rounded-[3px] border border-dashed border-line-strong text-muted transition-colors hover:border-accent hover:text-accent">
                <svg lucidePlus [size]="22" [strokeWidth]="1.5" aria-hidden="true"></svg>
                <span>{{ 'campanhas.nova' | t }}</span>
              </button>
            </li>
          }
          @for (c of campaigns(); track c.id) {
            <li class="group">
              <a [routerLink]="['/mestre/campanhas', c.id]" class="block" [attr.aria-label]="c.name">
                <nx-tomo class="group-hover:-translate-y-0.5" [id]="c.id" [nome]="c.name" [sistema]="c.gameSystem || ''"
                  [capa]="c.hasCover ? api.coverUrl(c.id, c.version) : null" [arquivada]="c.status === 'Archived'" />
              </a>
              <div class="mt-2.5 flex items-start justify-between gap-2">
                <div class="min-w-0">
                  @if (c.hasCover) {
                    <p class="nx-title truncate text-lg">{{ c.name }}</p>
                  }
                  @if (c.status === 'Archived') {
                    <nx-badge tom="alerta" class="mb-1">{{ 'campanhas.arquivada' | t }}</nx-badge>
                  }
                  <p class="text-sm leading-snug text-muted">
                    <span class="block">{{ i18n.count('campanhas.salas', c.roomCount) }}</span>
                    <span class="block" [title]="i18n.date(c.updatedAt)">{{ 'campanhas.alterada' | t: { quando: i18n.day(c.updatedAt) } }}</span>
                  </p>
                </div>
                <span class="-mr-1.5 flex opacity-0 transition-opacity focus-within:opacity-100 group-hover:opacity-100">
                  <button nxButton variante="fantasma" tamanho="icone" type="button" (click)="duplicate(c)"
                    [attr.aria-label]="'campanhas.duplicar' | t: { nome: c.name }" [title]="'campanhas.duplicarCurto' | t">
                    <svg lucideCopy [size]="15"></svg>
                  </button>
                  @if (c.status === 'Active') {
                    <button nxButton variante="fantasma" tamanho="icone" type="button" (click)="archive(c)"
                      [attr.aria-label]="'campanhas.arquivar' | t: { nome: c.name }" [title]="'campanhas.arquivarCurto' | t">
                      <svg lucideArchive [size]="15"></svg>
                    </button>
                  } @else {
                    <button nxButton variante="fantasma" tamanho="icone" type="button" (click)="restore(c)"
                      [attr.aria-label]="'campanhas.restaurar' | t: { nome: c.name }" [title]="'campanhas.restaurarCurto' | t">
                      <svg lucideArchiveRestore [size]="15"></svg>
                    </button>
                  }
                </span>
              </div>
            </li>
          }
        </ul>
        @if (campaigns().length === 0 && showArchived()) {
          <p class="text-muted">{{ 'campanhas.semArquivadas' | t }}</p>
        }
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
