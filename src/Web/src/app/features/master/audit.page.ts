import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { LucideUserX } from '@lucide/angular';
import { Api, ApiError } from '../../core/api/api.service';
import { AuditEntry, KnownIdentity } from '../../core/api/models';
import { ToastService } from '../../core/feedback/toast.service';
import { I18n, TranslatePipe } from '../../core/i18n/i18n.service';
import { NxBadge } from '../../ui/badge';
import { NxButton } from '../../ui/button';
import { Confirm } from '../../ui/confirm-dialog';
import { NxPageHeader } from '../../ui/page-header';

@Component({
  selector: 'nx-audit-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [NxPageHeader, NxButton, NxBadge, TranslatePipe, LucideUserX],
  template: `
    <nx-page-header [titulo]="'auditoria.titulo' | t" />

    <div class="mt-8 grid gap-x-14 gap-y-12 xl:grid-cols-[minmax(0,1fr)_20rem]">
      <section aria-labelledby="registro-titulo">
        <h2 id="registro-titulo" class="nx-title nx-rule-head text-2xl">{{ 'auditoria.registro' | t }}</h2>
        @if (entries().length === 0) {
          <p class="mt-3 text-muted">{{ 'auditoria.vazio' | t }}</p>
        } @else {
          @for (day of days(); track day.key) {
            <h3 class="nx-sc mt-6 border-b border-line-strong pb-1 text-sm">{{ i18n.day(day.date) }}</h3>
            <ol>
              @for (e of day.entries; track e.id) {
                <li class="grid grid-cols-[3.6rem_minmax(0,1fr)] gap-x-4 border-b border-line py-2 last:border-b-0 sm:grid-cols-[3.6rem_14rem_minmax(0,1fr)]">
                  <time class="nx-num pt-0.5 text-muted" [attr.datetime]="e.occurredAt">{{ i18n.time(e.occurredAt) }}</time>
                  <span>{{ i18n.t('acao.' + e.action) }}</span>
                  <span class="col-start-2 truncate text-muted sm:col-start-auto">{{ e.details ?? '' }}</span>
                </li>
              }
            </ol>
          }
        }
      </section>

      <aside aria-labelledby="identidades-titulo">
        <h2 id="identidades-titulo" class="nx-title nx-rule-head text-2xl">{{ 'auditoria.identidades' | t }}</h2>
        @if (identities().length === 0) {
          <p class="mt-3 text-sm text-muted">{{ 'auditoria.semIdentidades' | t }}</p>
        } @else {
          <ul class="mt-2">
            @for (i of identities(); track i.identityId) {
              <li class="flex items-center gap-3 border-b border-line py-3 last:border-b-0">
                <div class="min-w-0 flex-1">
                  <p class="font-medium" [class.line-through]="i.revoked" [class.text-muted]="i.revoked">{{ i.displayName }}</p>
                  <p class="truncate text-sm text-muted">{{ i.rooms.join(', ') || ('auditoria.semSalas' | t) }}</p>
                  <p class="text-sm text-muted">{{ 'auditoria.vistoEm' | t: { quando: i18n.date(i.lastSeenAt) } }}</p>
                </div>
                @if (i.revoked) {
                  <nx-badge tom="perigo">{{ 'auditoria.revogada' | t }}</nx-badge>
                } @else {
                  <button nxButton variante="fantasma" tamanho="icone" type="button" (click)="revoke(i)"
                    [attr.aria-label]="'auditoria.revogarNome' | t: { nome: i.displayName }" [title]="'auditoria.revogar' | t">
                    <svg lucideUserX [size]="16" class="text-danger"></svg>
                  </button>
                }
              </li>
            }
          </ul>
        }
      </aside>
    </div>
  `,
})
export class AuditPage {
  protected readonly i18n = inject(I18n);
  private readonly api = inject(Api);
  private readonly toast = inject(ToastService);
  private readonly confirm = inject(Confirm);
  protected readonly entries = signal<AuditEntry[]>([]);
  protected readonly identities = signal<KnownIdentity[]>([]);

  /** Registro agrupado por dia, na ordem em que chega (mais recente primeiro). */
  protected readonly days = computed(() => {
    const groups: { key: string; date: string; entries: AuditEntry[] }[] = [];
    for (const entry of this.entries()) {
      const key = new Date(entry.occurredAt).toDateString();
      const last = groups.at(-1);
      if (last?.key === key) {
        last.entries.push(entry);
      } else {
        groups.push({ key, date: entry.occurredAt, entries: [entry] });
      }
    }
    return groups;
  });

  constructor() {
    void this.load();
  }

  protected async revoke(identity: KnownIdentity): Promise<void> {
    const ok = await this.confirm.ask({
      title: this.i18n.t('auditoria.revogarTitulo', { nome: identity.displayName }),
      message: this.i18n.t('auditoria.revogarMensagem'),
      confirmLabel: this.i18n.t('auditoria.revogar'),
      danger: true,
    });
    if (!ok) {
      return;
    }
    try {
      await this.api.revokeIdentity(identity.identityId);
      this.toast.show(this.i18n.t('auditoria.revogadaAviso'), 'sucesso');
      await this.load();
    } catch (e) {
      this.toast.show(ApiError.from(e).message, 'erro');
    }
  }

  private async load(): Promise<void> {
    const [entries, identities] = await Promise.all([this.api.audit(), this.api.identities()]);
    this.entries.set(entries);
    this.identities.set(identities);
  }
}
