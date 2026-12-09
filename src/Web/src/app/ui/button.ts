import { Directive, computed, input } from '@angular/core';

export type ButtonVariant = 'primario' | 'secundario' | 'fantasma' | 'perigo';

const BASE =
  'inline-flex items-center justify-center gap-2 rounded-[3px] font-medium transition-colors duration-100 ' +
  'disabled:cursor-not-allowed disabled:opacity-45 select-none whitespace-nowrap active:translate-y-px disabled:active:translate-y-0';

// A borda inferior mais grossa dá aos botões cheios a sensação de tecla.
const VARIANTS: Record<ButtonVariant, string> = {
  primario: 'border border-b-2 border-accent [border-bottom-color:var(--nx-accent-edge)] bg-accent text-on-accent hover:brightness-105',
  secundario: 'border border-b-2 border-line-strong bg-surface-2 text-ink hover:border-accent hover:text-accent',
  fantasma: 'text-muted hover:bg-surface-2 hover:text-ink',
  perigo: 'border border-danger/60 text-danger hover:bg-danger/10',
};

const SIZES = { sm: 'h-8 px-3 text-sm', md: 'h-9 px-4 text-[0.95rem]', icone: 'h-8 w-8' } as const;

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
