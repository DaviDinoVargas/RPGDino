import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Cabeçalho de página: cabeço corrido opcional (onde estou), título e ações. */
@Component({
  selector: 'nx-page-header',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block border-b border-line pb-4' },
  template: `
    <ng-content select="[contexto]" />
    <div class="flex flex-wrap items-end justify-between gap-x-6 gap-y-3">
      <h1 class="nx-title text-[2.6rem] leading-none sm:text-5xl">{{ titulo() }}</h1>
      <div class="flex flex-wrap items-center gap-3"><ng-content /></div>
    </div>
  `,
})
export class NxPageHeader {
  readonly titulo = input.required<string>();
}
