import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

/**
 * Exibe o QR Code (SVG gerado pelo servidor) como imagem. Um SVG dentro de <img>
 * não executa scripts, então não é preciso confiar no conteúdo como HTML.
 */
@Component({
  selector: 'nx-qr-image',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<img [src]="src()" [alt]="alt()" class="h-full w-full rounded-md" />`,
})
export class NxQrImage {
  readonly svg = input.required<string>();
  readonly alt = input.required<string>();
  protected readonly src = computed(() => `data:image/svg+xml;base64,${btoa(unescape(encodeURIComponent(this.svg())))}`);
}
