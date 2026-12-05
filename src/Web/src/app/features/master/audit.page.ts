import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { LucideUserX } from '@lucide/angular';
import { Api, ApiError } from '../../core/api/api.service';
import { AuditEntry, KnownIdentity } from '../../core/api/models';
import { ToastService } from '../../core/feedback/toast.service';
import { I18n, TranslatePipe } from '../../core/i18n/i18n.service';
import { NxBadge } from '../../ui/badge';
import { NxButton } from '../../ui/button';
import { Confirm } from '../../ui/confirm-dialog';
import { NxPanel } from '../../ui/panel';

@Component({
  selector: 'nx-audit-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [NxPanel, NxButton, NxBadge, TranslatePipe, LucideUserX],
  template: `
    <p class="nx-eyebrow">{{ 'auditoria.sobrelinha' | t }}</p>
    <h1 class="nx-title mt-1 text-4xl">{{ 'auditoria.titulo' | t }}</h1>

    <div class="mt-6 grid gap-6 lg:grid-cols-[1fr_24rem]">
      <nx-panel [titulo]="'auditoria.registro' | t">
        @if (entries().length === 0) {
          <p class="text-sm text-muted">{{ 'auditoria.vazio' | t }}</p>
        } @else {
          <div class="overflow-x-auto">
            <table class="w-full text-left text-sm">
              <caption class="sr-only">{{ 'auditoria.registro' | t }}</caption>
              <thead class="nx-eyebrow border-b border-line">
                <tr>
                  <th scope="col" class="py-2 pr-4 font-semibold">{{ 'auditoria.quando' | t }}</th>
                  <th scope="col" class="py-2 pr-4 font-semibold">{{ 'auditoria.acao' | t }}</th>
                  <th scope="col" class="py-2 font-semibold">{{ 'auditoria.detalhes' | t }}</th>
                </tr>
              </thead>
              <tbody class="divide-y divide-line">
                @for (e of entries(); track e.id) {
                  <tr>
                    <td class="whitespace-nowrap py-2 pr-4 text-muted">{{ i18n.date(e.occurredAt) }}</td>
                    <td class="py-2 pr-4">{{ i18n.t('acao.' + e.action) }}</td>
                    <td class="py-2 text-muted">{{ e.details ?? '—' }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }
      </nx-panel>

      <nx-panel class="self-start" [titulo]="'auditoria.identidades' | t" [sobrelinha]="'auditoria.identidadesSobrelinha' | t">
        @if (identities().length === 0) {
          <p class="text-sm text-muted">{{ 'auditoria.semIdentidades' | t }}</p>
        } @else {
          <ul class="divide-y divide-line">
            @for (i of identities(); track i.identityId) {
              <li class="flex items-center gap-3 py-3">
                <div class="min-w-0 flex-1">
                  <p class="font-medium">{{ i.displayName }}</p>
                  <p class="truncate text-xs text-muted">{{ i.rooms.join(', ') || ('auditoria.semSalas' | t) }} · {{ i18n.date(i.lastSeenAt) }}</p>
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
      </nx-panel>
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
