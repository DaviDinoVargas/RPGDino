import { ChangeDetectionStrategy, Component, computed, effect, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Campaign, SaveCampaign } from '../../core/api/models';
import { I18n, TranslatePipe } from '../../core/i18n/i18n.service';
import { NxButton } from '../../ui/button';
import { NxField } from '../../ui/field';

/** Formulário de criação e edição de campanha. */
@Component({
  selector: 'nx-campaign-form',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, NxField, NxButton, TranslatePipe],
  template: `
    <form class="grid gap-4" (ngSubmit)="submit()" novalidate>
      <nx-field [rotulo]="'campanha.nome' | t" para="campanha-nome" [erro]="nameError()">
        <input id="campanha-nome" name="nome" class="nx-input" [(ngModel)]="name" maxlength="120" required
          [attr.aria-invalid]="!!nameError()" autocomplete="off" />
      </nx-field>
      <div class="grid gap-4 sm:grid-cols-2">
        <nx-field [rotulo]="'campanha.sistema' | t" para="campanha-sistema" [dica]="'campanha.sistemaDica' | t" [opcional]="'comum.opcional' | t">
          <input id="campanha-sistema" name="sistema" class="nx-input" [(ngModel)]="gameSystem" maxlength="80" />
        </nx-field>
        <nx-field [rotulo]="'campanha.ambientacao' | t" para="campanha-ambientacao" [opcional]="'comum.opcional' | t">
          <input id="campanha-ambientacao" name="ambientacao" class="nx-input" [(ngModel)]="setting" maxlength="120" />
        </nx-field>
      </div>
      <nx-field [rotulo]="'campanha.descricao' | t" para="campanha-descricao" [opcional]="'comum.opcional' | t">
        <textarea id="campanha-descricao" name="descricao" class="nx-input min-h-20" [(ngModel)]="description" maxlength="4000"></textarea>
      </nx-field>
      @if (completo()) {
        <nx-field [rotulo]="'campanha.historia' | t" para="campanha-historia" [opcional]="'comum.opcional' | t">
          <textarea id="campanha-historia" name="historia" class="nx-input min-h-36" [(ngModel)]="story" maxlength="20000"></textarea>
        </nx-field>
      }
      <div class="flex justify-end gap-2">
        <ng-content />
        <button nxButton variante="primario" type="submit" [disabled]="ocupado()">{{ rotuloEnviar() }}</button>
      </div>
    </form>
  `,
})
export class CampaignForm {
  readonly inicial = input<Campaign | null>(null);
  readonly completo = input(false);
  readonly ocupado = input(false);
  readonly rotuloEnviar = input.required<string>();
  readonly salvar = output<SaveCampaign>();

  protected name = '';
  protected gameSystem = '';
  protected setting = '';
  protected description = '';
  protected story = '';
  private readonly touched = signal(false);
  private readonly nameValue = signal('');
  private readonly i18n = inject(I18n);
  protected readonly nameError = computed(() => (this.touched() && !this.nameValue().trim() ? this.i18n.t('campanha.nomeObrigatorio') : null));

  constructor() {
    effect(() => {
      const c = this.inicial();
      if (c) {
        this.name = c.name;
        this.gameSystem = c.gameSystem;
        this.setting = c.setting;
        this.description = c.description;
        this.story = c.story;
      }
    });
  }

  protected submit(): void {
    this.touched.set(true);
    this.nameValue.set(this.name);
    if (!this.name.trim()) {
      return;
    }
    this.salvar.emit({
      name: this.name.trim(),
      gameSystem: this.gameSystem,
      setting: this.setting,
      description: this.description,
      story: this.story,
      expectedVersion: this.inicial()?.version,
    });
  }
}
