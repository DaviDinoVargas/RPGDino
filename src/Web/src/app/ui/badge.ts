import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

export type BadgeTone = 'neutro' | 'destaque' | 'sucesso' | 'alerta' | 'perigo' | 'secundario';

const TONES: Record<BadgeTone, string> = {
  neutro: 'border-line-strong text-muted',
  destaque: 'border-accent/60 text-accent',
  sucesso: 'border-success/60 text-success',
  alerta: 'border-warning/60 text-warning',
  perigo: 'border-danger/60 text-danger',
  secundario: 'border-secondary/60 text-secondary',
};

/** Carimbo de estado em versalete. Sempre leva texto: a cor não é o único indicador. */
@Component({
  selector: 'nx-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[class]': 'classes()' },
  template: `<ng-content />`,
})
export class NxBadge {
  readonly tom = input<BadgeTone>('neutro');
  protected readonly classes = computed(
    () => `inline-flex items-center gap-1 rounded-[2px] border px-1.5 font-sc text-[0.8rem] font-medium leading-5 tracking-wide ${TONES[this.tom()]}`,
  );
}
