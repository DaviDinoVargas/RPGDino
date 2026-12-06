import { Directive, computed, input } from '@angular/core';

export type ButtonVariant = 'primario' | 'secundario' | 'fantasma' | 'perigo';

const BASE =
  'inline-flex items-center justify-center gap-2 rounded-lg font-medium transition-colors duration-150 ' +
  'disabled:cursor-not-allowed disabled:opacity-50 select-none whitespace-nowrap';

const VARIANTS: Record<ButtonVariant, string> = {
  primario: 'bg-accent text-on-accent hover:brightness-110 active:brightness-95 shadow-sm',
  secundario: 'border border-line-strong bg-surface-2 text-ink hover:border-accent hover:text-accent',
  fantasma: 'text-muted hover:text-ink hover:bg-surface-2',
  perigo: 'border border-danger/60 text-danger hover:bg-danger hover:text-on-accent',
};

const SIZES = { sm: 'h-8 px-3 text-sm', md: 'h-10 px-4 text-sm', icone: 'h-9 w-9' } as const;

/** Botão do design system: <button nxButton variante="primario">. */
@Directive({
  selector: 'button[nxButton], a[nxButton]',
  host: { '[class]': 'classes()' },
})
export class NxButton {
  readonly variante = input<ButtonVariant>('secundario');
  readonly tamanho = input<keyof typeof SIZES>('md');
  protected readonly classes = computed(() => `${BASE} ${VARIANTS[this.variante()]} ${SIZES[this.tamanho()]}`);
}
