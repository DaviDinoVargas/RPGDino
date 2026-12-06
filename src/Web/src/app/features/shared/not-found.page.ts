import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { LucideCompass } from '@lucide/angular';
import { TranslatePipe } from '../../core/i18n/i18n.service';
import { NxButton } from '../../ui/button';
import { NxEmptyState } from '../../ui/empty-state';

@Component({
  selector: 'nx-not-found-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, NxEmptyState, NxButton, TranslatePipe, LucideCompass],
  template: `
    <nx-empty-state [titulo]="'naoEncontrado.titulo' | t" [descricao]="'naoEncontrado.descricao' | t">
      <svg icone lucideCompass [size]="36" [strokeWidth]="1.25"></svg>
      <a nxButton variante="primario" routerLink="/">{{ 'naoEncontrado.voltar' | t }}</a>
    </nx-empty-state>
  `,
})
export class NotFoundPage {}
