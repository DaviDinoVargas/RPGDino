import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Caixa para agrupar controles. Título opcional com ações à direita. */
@Component({
  selector: 'nx-panel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'nx-panel block' },
  template: `
    @if (titulo()) {
      <header class="flex items-center justify-between gap-4 px-5 pt-4">
        <h2 class="nx-title text-xl">{{ titulo() }}</h2>
        <div class="flex shrink-0 items-center gap-2"><ng-content select="[acoes]" /></div>
      </header>
    }
    <div [class]="compacto() ? 'p-3' : 'px-5 pb-5 pt-4'"><ng-content /></div>
  `,
})
export class NxPanel {
  readonly titulo = input<string>();
  readonly compacto = input(false);
}
