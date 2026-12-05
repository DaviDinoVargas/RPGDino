import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { SessionStore } from '../../core/auth/session.store';
import { ToastService } from '../../core/feedback/toast.service';
import { I18n, TranslatePipe } from '../../core/i18n/i18n.service';
import { Language, PreferencesStore, ThemeId } from '../../core/preferences/preferences.store';
import { NxButton } from '../../ui/button';
import { NxField } from '../../ui/field';
import { NxPanel } from '../../ui/panel';
import { NxSwitch } from '../../ui/switch';

@Component({
  selector: 'nx-preferences-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, NxPanel, NxField, NxSwitch, NxButton, TranslatePipe],
  template: `
    <p class="nx-eyebrow">{{ 'prefs.sobrelinha' | t }}</p>
    <h1 class="nx-title mt-1 text-4xl">{{ 'prefs.titulo' | t }}</h1>

    <div class="mt-6 grid max-w-4xl gap-6 md:grid-cols-2">
      <nx-panel [titulo]="'prefs.aparencia' | t">
        <fieldset>
          <legend class="mb-3 text-sm font-medium">{{ 'prefs.tema' | t }}</legend>
          <div class="grid grid-cols-3 gap-3">
            @for (theme of themes; track theme.id) {
              <label class="cursor-pointer rounded-lg border p-2 text-center text-xs transition-colors has-[:checked]:border-accent has-[:checked]:bg-accent-soft"
                [class.border-line]="prefs.value().theme !== theme.id">
                <input type="radio" name="tema" class="sr-only" [value]="theme.id" [checked]="prefs.value().theme === theme.id" (change)="setTheme(theme.id)" />
                <span class="mb-2 flex h-10 overflow-hidden rounded-md border border-line" aria-hidden="true">
                  @for (c of theme.swatch; track c) { <span class="flex-1" [style.background]="c"></span> }
                </span>
                {{ i18n.t('prefs.tema.' + theme.id) }}
              </label>
            }
          </div>
        </fieldset>
        <div class="mt-5">
          <nx-field [rotulo]="'prefs.tamanhoTexto' | t: { pct: pct() }" para="prefs-texto">
            <input id="prefs-texto" type="range" min="0.875" max="1.375" step="0.125" class="w-full accent-[var(--nx-accent)]"
              [ngModel]="prefs.value().textScale" (ngModelChange)="prefs.update({ textScale: +$event })" />
          </nx-field>
        </div>
        <div class="mt-5">
          <nx-switch id="prefs-movimento" [rotulo]="'prefs.reduzirMovimento' | t" [descricao]="'prefs.reduzirMovimentoDica' | t"
            [ligado]="prefs.value().reducedMotion" (ligadoChange)="prefs.update({ reducedMotion: $event })" />
        </div>
      </nx-panel>

      <div class="grid content-start gap-6">
        <nx-panel [titulo]="'prefs.idioma' | t">
          <nx-field [rotulo]="'prefs.idiomaInterface' | t" para="prefs-idioma">
            <select id="prefs-idioma" class="nx-input" [ngModel]="prefs.value().language" (ngModelChange)="setLanguage($event)">
              <option value="pt-BR">Português (Brasil)</option>
              <option value="en">English</option>
            </select>
          </nx-field>
        </nx-panel>

        @if (!session.isHost() && session.identity()) {
          <nx-panel [titulo]="'prefs.identidade' | t">
            <form class="grid gap-3" (ngSubmit)="rename()">
              <nx-field [rotulo]="'entrada.seuNome' | t" para="prefs-nome" [dica]="'prefs.identidadeDica' | t">
                <input id="prefs-nome" name="nome" class="nx-input" [(ngModel)]="name" maxlength="40" />
              </nx-field>
              <div class="flex justify-end"><button nxButton type="submit">{{ 'comum.salvar' | t }}</button></div>
            </form>
          </nx-panel>
        }
      </div>
    </div>
  `,
})
export class PreferencesPage {
  protected readonly prefs = inject(PreferencesStore);
  protected readonly session = inject(SessionStore);
  protected readonly i18n = inject(I18n);
  private readonly toast = inject(ToastService);
  protected name = this.session.displayName();
  protected readonly themes: Array<{ id: ThemeId; swatch: string[] }> = [
    { id: 'abismo', swatch: ['#111c20', '#22363b', '#dcb581', '#94c4b5'] },
    { id: 'pergaminho', swatch: ['#f3ede0', '#fbf7ee', '#8f6126', '#2f7465'] },
    { id: 'contraste', swatch: ['#000000', '#1c1c1c', '#ffd166', '#7ee0ff'] },
  ];

  protected pct(): number {
    return Math.round(this.prefs.value().textScale * 100);
  }

  protected setTheme(theme: ThemeId): void {
    this.prefs.update({ theme });
  }

  protected setLanguage(language: Language): void {
    this.prefs.update({ language });
  }

  protected async rename(): Promise<void> {
    if (!this.name.trim()) {
      return;
    }
    await this.session.rename(this.name.trim());
    this.toast.show(this.i18n.t('prefs.nomeAtualizado'), 'sucesso');
  }
}
