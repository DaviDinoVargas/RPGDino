import { Dialog, DialogRef, DIALOG_DATA } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { TranslatePipe } from '../core/i18n/i18n.service';
import { NxButton } from './button';

export interface ConfirmOptions {
  title: string;
  message: string;
  confirmLabel: string;
  danger?: boolean;
}

@Component({
  selector: 'nx-confirm-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [NxButton, TranslatePipe],
  host: { class: 'nx-panel nx-fade-in block w-[min(28rem,calc(100vw-2rem))] p-6' },
  template: `
    <h2 class="nx-title text-2xl" id="confirmacao-titulo">{{ data.title }}</h2>
    <p class="mt-3 text-sm text-muted" id="confirmacao-mensagem">{{ data.message }}</p>
    <div class="mt-6 flex justify-end gap-2">
      <button nxButton variante="fantasma" type="button" (click)="ref.close(false)">{{ 'comum.cancelar' | t }}</button>
      <button nxButton [variante]="data.danger ? 'perigo' : 'primario'" type="button" (click)="ref.close(true)" cdkFocusInitial>
        {{ data.confirmLabel }}
      </button>
    </div>
  `,
})
export class NxConfirmDialog {
  protected readonly data = inject<ConfirmOptions>(DIALOG_DATA);
  protected readonly ref = inject<DialogRef<boolean>>(DialogRef);
}

/** Confirmação para ações irreversíveis ou que afetam outros participantes. */
@Injectable({ providedIn: 'root' })
export class Confirm {
  private readonly dialog = inject(Dialog);

  async ask(options: ConfirmOptions): Promise<boolean> {
    const ref = this.dialog.open<boolean>(NxConfirmDialog, {
      data: options,
      ariaLabelledBy: 'confirmacao-titulo',
      ariaDescribedBy: 'confirmacao-mensagem',
      backdropClass: 'nx-backdrop',
    });
    return (await firstValueFrom(ref.closed)) === true;
  }
}
