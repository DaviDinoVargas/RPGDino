import { ChangeDetectionStrategy, Component, input, model } from '@angular/core';

/** Interruptor acessível (role="switch") com rótulo e descrição opcional. */
@Component({
  selector: 'nx-switch',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex items-start justify-between gap-4' },
  template: `
    <span class="min-w-0">
      <span class="block font-medium" [id]="id() + '-rotulo'">{{ rotulo() }}</span>
      @if (descricao()) {
        <span class="block text-sm text-muted" [id]="id() + '-descricao'">{{ descricao() }}</span>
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
      class="relative mt-0.5 inline-flex h-5 w-9 shrink-0 items-center rounded-[3px] border transition-colors disabled:opacity-45"
      [class]="ligado() ? 'border-accent bg-accent' : 'border-line-strong bg-sunken'"
    >
      <span
        class="inline-block h-3.5 w-3.5 rounded-[2px] transition-transform duration-150"
        [class]="ligado() ? 'translate-x-[1.1rem] bg-on-accent' : 'translate-x-0.5 bg-muted'"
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
