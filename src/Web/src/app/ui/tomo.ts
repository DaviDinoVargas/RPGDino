import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { NxBrandMark } from './brand-mark';

/** Cor de encadernação estável por campanha (o mesmo id sempre dá a mesma cor). */
export function tomoTone(id: string): number {
  let hash = 0;
  for (const ch of id) {
    hash = (hash * 31 + ch.charCodeAt(0)) | 0;
  }
  return Math.abs(hash) % 6;
}

/**
 * Capa vertical de campanha. Com imagem enviada, mostra a imagem; sem ela,
 * compõe uma capa tipográfica com moldura dourada.
 */
@Component({
  selector: 'nx-tomo',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [NxBrandMark],
  host: { class: 'block' },
  template: `
    <div class="nx-tomo transition-transform duration-200" [class]="tone()" [class.nx-tomo-img]="!!capa()"
      [class.grayscale]="arquivada()" [class.opacity-70]="arquivada()">
      @if (capa(); as src) {
        <img [src]="src" alt="" class="absolute inset-0 h-full w-full object-cover" />
      } @else {
        <div class="absolute inset-0 flex flex-col items-center justify-between py-[16%] pl-[22%] pr-[14%] text-center">
          <span class="font-sc text-[0.68rem] tracking-[0.16em] opacity-70">{{ sistema() }}</span>
          <span class="nx-title leading-[1.15] [text-wrap:balance]" [style.font-size.rem]="nome().length > 28 ? 1.1 : 1.35">{{ nome() }}</span>
          <nx-brand-mark class="opacity-40" [tamanho]="18" />
        </div>
      }
    </div>
  `,
})
export class NxTomo {
  readonly id = input.required<string>();
  readonly nome = input.required<string>();
  readonly sistema = input<string>('');
  readonly capa = input<string | null>(null);
  readonly arquivada = input(false);

  protected readonly tone = computed(() => `nx-tomo-${tomoTone(this.id())}`);
}
