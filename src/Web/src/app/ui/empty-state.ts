import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Vazio discreto, alinhado ao texto, com ação opcional. */
@Component({
  selector: 'nx-empty-state',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex flex-wrap items-center justify-between gap-4 rounded-[3px] border border-dashed border-line-strong px-5 py-5' },
  template: `
    <div class="min-w-0">
      <p class="nx-title text-lg">{{ titulo() }}</p>
      @if (descricao()) {
        <p class="mt-0.5 max-w-lg text-sm text-muted">{{ descricao() }}</p>
      }
    </div>
    <ng-content />
  `,
})
export class NxEmptyState {
  readonly titulo = input.required<string>();
  readonly descricao = input<string>();
}
