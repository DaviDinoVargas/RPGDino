import { Injectable, effect, signal } from '@angular/core';
import { get, set } from 'idb-keyval';

export type ThemeId = 'abismo' | 'pergaminho' | 'contraste';
export type Language = 'pt-BR' | 'en';

export interface Preferences {
  theme: ThemeId;
  language: Language;
  textScale: number;
  reducedMotion: boolean;
}

const KEY = 'nexus:preferencias';

const DEFAULTS: Preferences = {
  theme: 'abismo',
  language: navigator.language?.toLowerCase().startsWith('pt') ? 'pt-BR' : 'en',
  textScale: 1,
  reducedMotion: globalThis.matchMedia?.('(prefers-reduced-motion: reduce)').matches ?? false,
};

/** Preferências locais de interface, guardadas no IndexedDB do navegador. */
@Injectable({ providedIn: 'root' })
export class PreferencesStore {
  readonly value = signal<Preferences>(DEFAULTS);
  private loaded = false;

  constructor() {
    effect(() => this.apply(this.value()));
  }

  async load(): Promise<void> {
    try {
      const saved = await get<Partial<Preferences>>(KEY);
      if (saved) {
        this.value.set({ ...DEFAULTS, ...saved });
      }
    } catch {
      // IndexedDB indisponível (modo privado): mantém os padrões em memória.
    }
    this.loaded = true;
  }

  update(change: Partial<Preferences>): void {
    this.value.update((current) => ({ ...current, ...change }));
    if (this.loaded) {
      void set(KEY, this.value()).catch(() => undefined);
    }
  }

  private apply(p: Preferences): void {
    const root = document.documentElement;
    root.dataset['theme'] = p.theme;
    root.dataset['motion'] = p.reducedMotion ? 'reduzido' : 'normal';
    root.style.setProperty('--nx-text-scale', String(p.textScale));
    root.lang = p.language;
  }
}
