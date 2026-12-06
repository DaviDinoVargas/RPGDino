import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Painel com cabeçalho opcional (sobrelinha, título e ações). */
@Component({
  selector: 'nx-panel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'nx-panel block' },
  template: `
    @if (titulo() || sobrelinha()) {
      <header class="flex items-start justify-between gap-4 border-b border-line px-5 py-4">
        <div class="min-w-0">
          @if (sobrelinha()) {
            <p class="nx-eyebrow">{{ sobrelinha() }}</p>
          }
          @if (titulo()) {
            <h2 class="nx-title mt-0.5 text-2xl">{{ titulo() }}</h2>
          }
        </div>
        <div class="flex shrink-0 items-center gap-2"><ng-content select="[acoes]" /></div>
      </header>
    }
    <div [class]="compacto() ? 'p-3' : 'p-5'"><ng-content /></div>
  `,
})
export class NxPanel {
  readonly titulo = input<string>();
  readonly sobrelinha = input<string>();
  readonly compacto = input(false);
}
