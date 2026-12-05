import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Rótulo, dica e erro de um campo. O controle é projetado e associado pelo atributo "para". */
@Component({
  selector: 'nx-field',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  template: `
    <label [attr.for]="para()" class="mb-1.5 block text-sm font-medium text-ink">
      {{ rotulo() }}
      @if (opcional()) {
        <span class="ml-1 text-xs font-normal text-muted">({{ opcional() }})</span>
      }
    </label>
    <ng-content />
    @if (erro()) {
      <p class="mt-1.5 text-sm text-danger" role="alert" [id]="para() + '-erro'">{{ erro() }}</p>
    } @else if (dica()) {
      <p class="mt-1.5 text-xs text-muted" [id]="para() + '-dica'">{{ dica() }}</p>
    }
  `,
})
export class NxField {
  readonly rotulo = input.required<string>();
  readonly para = input.required<string>();
  readonly dica = input<string>();
  readonly erro = input<string | null>();
  readonly opcional = input<string>();
}
