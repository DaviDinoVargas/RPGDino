import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '../../core/i18n/i18n.service';
import { NxButton } from '../../ui/button';


@Component({
  selector: 'nx-not-found-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, NxButton, TranslatePipe],
  template: `
    <section class="mx-auto max-w-md py-16 text-center">
      <p class="nx-code text-6xl text-line-strong" aria-hidden="true">404</p>
      <h1 class="nx-title mt-4 text-4xl">{{ 'naoEncontrado.titulo' | t }}</h1>
      <p class="mt-3 text-muted">{{ 'naoEncontrado.descricao' | t }}</p>
      <a nxButton variante="primario" class="mt-7" routerLink="/">{{ 'naoEncontrado.voltar' | t }}</a>
    </section>
  `,
})
export class NotFoundPage {}
