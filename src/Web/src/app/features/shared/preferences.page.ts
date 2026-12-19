import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { SessionStore } from '../../core/auth/session.store';
import { ToastService } from '../../core/feedback/toast.service';
import { I18n, TranslatePipe } from '../../core/i18n/i18n.service';
import { Language, PreferencesStore, ThemeId } from '../../core/preferences/preferences.store';
import { NxButton } from '../../ui/button';
import { NxPageHeader } from '../../ui/page-header';
import { NxSettingRow } from '../../ui/setting-row';
import { NxSwitch } from '../../ui/switch';

@Component({
  selector: 'nx-preferences-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, NxPageHeader, NxSettingRow, NxSwitch, NxButton, TranslatePipe],
  template: `
    <nx-page-header [titulo]="'prefs.titulo' | t">
      <span class="text-sm text-muted">{{ 'prefs.sobrelinha' | t }}</span>
    </nx-page-header>

    <div class="mt-8 max-w-3xl">
      <h2 class="nx-title nx-rule-head text-2xl">{{ 'prefs.aparencia' | t }}</h2>
      <div class="mt-1">
        <nx-setting-row [rotulo]="'prefs.tema' | t">
          <fieldset>
            <legend class="sr-only">{{ 'prefs.tema' | t }}</legend>
            <div class="flex flex-wrap gap-4">
              @for (theme of themes; track theme.id) {
                <label class="group cursor-pointer text-center text-sm">
                  <input type="radio" name="tema" class="peer sr-only" [value]="theme.id" [checked]="prefs.value().theme === theme.id" (change)="setTheme(theme.id)" />
                  <span class="block w-28 rounded-[3px] border-2 border-transparent p-0.5 peer-checked:border-accent peer-focus-visible:outline peer-focus-visible:outline-2 peer-focus-visible:outline-accent" aria-hidden="true">
                    <span class="block h-16 rounded-[2px] px-2.5 py-2 text-left" [style.background]="theme.bg" [style.color]="theme.ink">
                      <span class="block font-display text-lg leading-none">Aa</span>
                      <span class="mt-2 block h-[3px] w-8" [style.background]="theme.accent"></span>
                      <span class="mt-1.5 block h-px w-full opacity-30" [style.background]="theme.ink"></span>
                    </span>
                  </span>
                  <span class="mt-1 block text-muted peer-checked:text-ink">{{ i18n.t('prefs.tema.' + theme.id) }}</span>
                </label>
              }
            </div>
          </fieldset>
        </nx-setting-row>
        <nx-setting-row [rotulo]="'prefs.tamanhoTexto' | t: { pct: pct() }" para="prefs-texto">
          <input id="prefs-texto" type="range" min="0.875" max="1.375" step="0.125" class="w-full max-w-xs accent-[var(--nx-accent)]"
            [ngModel]="prefs.value().textScale" (ngModelChange)="prefs.update({ textScale: +$event })" />
        </nx-setting-row>
        <nx-setting-row [rotulo]="'prefs.movimento' | t">
          <nx-switch id="prefs-movimento" [rotulo]="'prefs.reduzirMovimento' | t" [descricao]="'prefs.reduzirMovimentoDica' | t"
            [ligado]="prefs.value().reducedMotion" (ligadoChange)="prefs.update({ reducedMotion: $event })" />
        </nx-setting-row>
        <nx-setting-row [rotulo]="'prefs.idiomaInterface' | t" para="prefs-idioma">
          <select id="prefs-idioma" class="nx-input max-w-xs" [ngModel]="prefs.value().language" (ngModelChange)="setLanguage($event)">
            <option value="pt-BR">Português (Brasil)</option>
            <option value="en">English</option>
          </select>
        </nx-setting-row>
      </div>

      @if (!session.isHost() && session.identity()) {
        <h2 class="nx-title nx-rule-head mt-10 text-2xl">{{ 'prefs.identidade' | t }}</h2>
        <form class="mt-1" (ngSubmit)="rename()">
          <nx-setting-row [rotulo]="'entrada.seuNome' | t" para="prefs-nome" [dica]="'prefs.identidadeDica' | t">
            <div class="flex max-w-sm gap-2">
              <input id="prefs-nome" name="nome" class="nx-input" [(ngModel)]="name" maxlength="40" />
              <button nxButton type="submit">{{ 'comum.salvar' | t }}</button>
            </div>
          </nx-setting-row>
        </form>
      }
    </div>
  `,
})
export class PreferencesPage {
  protected readonly prefs = inject(PreferencesStore);
  protected readonly session = inject(SessionStore);
  protected readonly i18n = inject(I18n);
  private readonly toast = inject(ToastService);
  protected name = this.session.displayName();
  // Cores fixas de cada tema para a miniatura (independem do tema ativo).
  protected readonly themes: Array<{ id: ThemeId; bg: string; ink: string; accent: string }> = [
    { id: 'abismo', bg: '#1b1815', ink: '#ece3d3', accent: '#e0a04a' },
    { id: 'pergaminho', bg: '#f8f3e8', ink: '#2a231a', accent: '#9a5a14' },
    { id: 'contraste', bg: '#000000', ink: '#ffffff', accent: '#ffd166' },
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
