import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

export type BadgeTone = 'neutro' | 'destaque' | 'sucesso' | 'alerta' | 'perigo' | 'secundario';

const TONES: Record<BadgeTone, string> = {
  neutro: 'border-line-strong text-muted',
  destaque: 'border-accent/50 bg-accent-soft text-accent',
  sucesso: 'border-success/50 text-success',
  alerta: 'border-warning/50 text-warning',
  perigo: 'border-danger/50 text-danger',
  secundario: 'border-secondary/50 text-secondary',
};

/** Selo de estado. Sempre acompanha texto: a cor não é o único indicador. */
@Component({
  selector: 'nx-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[class]': 'classes()' },
  template: `<ng-content />`,
})
export class NxBadge {
  readonly tom = input<BadgeTone>('neutro');
  protected readonly classes = computed(
    () => `inline-flex items-center gap-1 rounded-full border px-2 py-0.5 text-xs font-medium ${TONES[this.tom()]}`,
  );
}
