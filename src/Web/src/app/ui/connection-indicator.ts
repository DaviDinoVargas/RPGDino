import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { I18n } from '../core/i18n/i18n.service';
import { ConnectionState } from '../core/realtime/realtime-channel';

/** Estado da conexão em tempo real, com latência quando conectado. */
@Component({
  selector: 'nx-connection-indicator',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'inline-flex items-center gap-1.5 text-sm text-muted', role: 'status', 'aria-live': 'polite' },
  template: `
    <span class="inline-block h-2 w-2 rounded-[1px]" [class]="dot()" aria-hidden="true"></span>
    <span>{{ label() }}</span>
  `,
})
export class NxConnectionIndicator {
  private readonly i18n = inject(I18n);
  readonly estado = input.required<ConnectionState>();
  readonly latencia = input<number | null>(null);

  protected readonly dot = computed(() =>
    ({ conectado: 'bg-success', conectando: 'bg-warning', reconectando: 'bg-warning', desconectado: 'bg-danger' })[this.estado()],
  );

  protected readonly label = computed(() => {
    const state = this.i18n.t(`conexao.${this.estado()}`);
    const latency = this.latencia();
    return this.estado() === 'conectado' && latency !== null ? `${state}, ${latency} ms` : state;
  });
}
