import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/**
 * Monograma do Nexus: a face em pipa de um d10, com o "N" traçado pelas arestas.
 * Desenhado à mão em grade de 48 px; herda a cor do texto.
 */
@Component({
  selector: 'nx-brand-mark',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'inline-block shrink-0', 'aria-hidden': 'true' },
  template: `
    <svg viewBox="0 0 48 48" [attr.width]="tamanho()" [attr.height]="tamanho()" fill="none" stroke="currentColor"
      stroke-linejoin="round" stroke-linecap="round">
      <path d="M24 2.5 44.5 21 24 45.5 3.5 21Z" stroke-width="2.6" />
      <path d="M15.5 30.5V17.5L32.5 30.5V17.5" stroke-width="2.6" />
      <path d="M24 2.5 15.5 17.5M24 2.5l8.5 15M3.5 21l12 9.5M44.5 21l-12 9.5M24 45.5l-8.5-15M24 45.5l8.5-15" stroke-width="1.2" opacity=".55" />
    </svg>
  `,
})
export class NxBrandMark {
  readonly tamanho = input(32);
}
