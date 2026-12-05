import { ChangeDetectionStrategy, Component, input, model } from '@angular/core';

/** Interruptor acessível (role="switch") com rótulo e descrição. */
@Component({
  selector: 'nx-switch',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex items-start justify-between gap-4' },
  template: `
    <span class="min-w-0">
      <span class="block text-sm font-medium" [id]="id() + '-rotulo'">{{ rotulo() }}</span>
      @if (descricao()) {
        <span class="block text-xs text-muted" [id]="id() + '-descricao'">{{ descricao() }}</span>
      }
    </span>
    <button
      type="button"
      role="switch"
      [id]="id()"
      [attr.aria-checked]="ligado()"
      [attr.aria-labelledby]="id() + '-rotulo'"
      [attr.aria-describedby]="descricao() ? id() + '-descricao' : null"
      [disabled]="desabilitado()"
      (click)="ligado.set(!ligado())"
      class="relative mt-0.5 inline-flex h-6 w-11 shrink-0 items-center rounded-full border transition-colors disabled:opacity-50"
      [class]="ligado() ? 'border-accent bg-accent' : 'border-line-strong bg-surface-2'"
    >
      <span
        class="inline-block h-4 w-4 rounded-full shadow transition-transform"
        [class]="ligado() ? 'translate-x-6 bg-on-accent' : 'translate-x-1 bg-muted'"
      ></span>
    </button>
  `,
})
export class NxSwitch {
  readonly id = input.required<string>();
  readonly rotulo = input.required<string>();
  readonly descricao = input<string>();
  readonly desabilitado = input(false);
  readonly ligado = model(false);
}
