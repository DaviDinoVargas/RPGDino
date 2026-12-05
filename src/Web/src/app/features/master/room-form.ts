import { ChangeDetectionStrategy, Component, effect, input, output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CreateRoom, RoomAdmin, RoomVisibility } from '../../core/api/models';
import { TranslatePipe } from '../../core/i18n/i18n.service';
import { NxButton } from '../../ui/button';
import { NxField } from '../../ui/field';
import { NxSwitch } from '../../ui/switch';

/** Configurações de sala usadas na criação e no console do mestre. */
@Component({
  selector: 'nx-room-form',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, NxField, NxSwitch, NxButton, TranslatePipe],
  template: `
    <form class="grid gap-4" (ngSubmit)="submit()" novalidate>
      <div class="grid gap-4 sm:grid-cols-[1fr_9rem]">
        <nx-field [rotulo]="'sala.nome' | t" para="sala-nome">
          <input id="sala-nome" name="nome" class="nx-input" [(ngModel)]="name" maxlength="80" required autocomplete="off" />
        </nx-field>
        <nx-field [rotulo]="'sala.limite' | t" para="sala-limite">
          <input id="sala-limite" name="limite" type="number" min="1" max="32" class="nx-input" [(ngModel)]="maxPlayers" />
        </nx-field>
      </div>
      @if (!inicial()) {
        <nx-field [rotulo]="'sala.senha' | t" para="sala-senha" [opcional]="'comum.opcional' | t" [dica]="'sala.senhaDica' | t">
          <input id="sala-senha" name="senha" type="password" class="nx-input" [(ngModel)]="password" maxlength="128" autocomplete="new-password" />
        </nx-field>
      }
      <fieldset class="grid gap-4 rounded-lg border border-line p-4">
        <legend class="nx-eyebrow px-1">{{ 'sala.acesso' | t }}</legend>
        <nx-switch id="sala-publica" [rotulo]="'sala.publica' | t" [descricao]="'sala.publicaDica' | t" [(ligado)]="isPublic" />
        <nx-switch id="sala-aprovacao" [rotulo]="'sala.aprovacao' | t" [descricao]="'sala.aprovacaoDica' | t" [(ligado)]="requireApproval" />
        <nx-switch id="sala-espectadores" [rotulo]="'sala.espectadores' | t" [descricao]="'sala.espectadoresDica' | t" [(ligado)]="allowSpectators" />
      </fieldset>
      <div class="flex justify-end gap-2">
        <ng-content />
        <button nxButton variante="primario" type="submit" [disabled]="ocupado() || !name.trim()">{{ rotuloEnviar() }}</button>
      </div>
    </form>
  `,
})
export class RoomForm {
  readonly inicial = input<RoomAdmin | null>(null);
  readonly ocupado = input(false);
  readonly rotuloEnviar = input.required<string>();
  readonly salvar = output<CreateRoom>();

  protected name = 'Mesa principal';
  protected maxPlayers = 6;
  protected password = '';
  protected isPublic = false;
  protected requireApproval = true;
  protected allowSpectators = true;

  constructor() {
    effect(() => {
      const r = this.inicial();
      if (r) {
        this.name = r.name;
        this.maxPlayers = r.maxPlayers;
        this.isPublic = r.visibility === 'Public';
        this.requireApproval = r.requireApproval;
        this.allowSpectators = r.allowSpectators;
      }
    });
  }

  protected submit(): void {
    const visibility: RoomVisibility = this.isPublic ? 'Public' : 'Private';
    this.salvar.emit({
      name: this.name.trim(),
      maxPlayers: Math.min(32, Math.max(1, Number(this.maxPlayers) || 1)),
      visibility,
      allowSpectators: this.allowSpectators,
      requireApproval: this.requireApproval,
      password: this.password || null,
    });
  }
}
