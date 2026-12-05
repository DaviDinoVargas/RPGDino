import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'nx-empty-state',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex flex-col items-center justify-center gap-2 rounded-lg border border-dashed border-line px-6 py-10 text-center' },
  template: `
    <div class="text-accent" aria-hidden="true"><ng-content select="[icone]" /></div>
    <p class="nx-title text-xl">{{ titulo() }}</p>
    @if (descricao()) {
      <p class="max-w-md text-sm text-muted">{{ descricao() }}</p>
    }
    <div class="mt-2"><ng-content /></div>
  `,
})
export class NxEmptyState {
  readonly titulo = input.required<string>();
  readonly descricao = input<string>();
}
