import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { I18n } from '../core/i18n/i18n.service';
import { ConnectionState } from '../core/realtime/realtime-channel';

/** Indicador de conexão em tempo real com latência. */
@Component({
  selector: 'nx-connection-indicator',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'inline-flex items-center gap-2 text-xs text-muted', role: 'status', 'aria-live': 'polite' },
  template: `
    <span class="relative flex h-2.5 w-2.5" aria-hidden="true">
      @if (estado() === 'conectado') {
        <span class="absolute inline-flex h-full w-full animate-ping rounded-full bg-success opacity-40"></span>
      }
      <span class="relative inline-flex h-2.5 w-2.5 rounded-full" [class]="dot()"></span>
    </span>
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
    return this.estado() === 'conectado' && latency !== null ? `${state} · ${latency} ms` : state;
  });
}
