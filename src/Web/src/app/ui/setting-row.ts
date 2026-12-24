import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Linha de ficha de configuração: rótulo e explicação à esquerda, controle à direita. */
@Component({
  selector: 'nx-setting-row',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'grid gap-x-8 gap-y-2 border-b border-line py-5 last:border-b-0 sm:grid-cols-[13rem_minmax(0,1fr)]' },
  template: `
    <div>
      @if (para()) {
        <label [attr.for]="para()" class="font-medium">{{ rotulo() }}</label>
      } @else {
        <p class="font-medium">{{ rotulo() }}</p>
      }
      @if (dica()) {
        <p class="mt-0.5 text-sm text-muted">{{ dica() }}</p>
      }
    </div>
    <div class="min-w-0"><ng-content /></div>
  `,
})
export class NxSettingRow {
  readonly rotulo = input.required<string>();
  readonly para = input<string>();
  readonly dica = input<string>();
}
