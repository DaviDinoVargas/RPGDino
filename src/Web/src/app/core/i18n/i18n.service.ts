import { Injectable, Pipe, PipeTransform, computed, inject } from '@angular/core';
import { PreferencesStore } from '../preferences/preferences.store';
import { EN } from './en';
import { PT_BR, TranslationKey } from './pt-br';

const DICTIONARIES = { 'pt-BR': PT_BR, en: EN } as const;

/** Traduções em tempo de execução. Novos idiomas: acrescente um dicionário com as mesmas chaves. */
@Injectable({ providedIn: 'root' })
export class I18n {
  private readonly prefs = inject(PreferencesStore);
  readonly language = computed(() => this.prefs.value().language);
  private readonly dictionary = computed(() => DICTIONARIES[this.language()]);

  /** Aceita também chaves compostas em tempo de execução (ex.: 'acao.' + codigo); sem tradução, devolve a chave. */
  t(key: TranslationKey | (string & {}), params?: Record<string, string | number>): string {
    const known = key as TranslationKey;
    let text: string = this.dictionary()[known] ?? PT_BR[known] ?? key;
    if (params) {
      for (const [name, value] of Object.entries(params)) {
        text = text.replaceAll(`{${name}}`, String(value));
      }
    }
    return text;
  }

  /**
   * Contagem com plural: usa "<chave>.zero" e "<chave>.um" quando existirem
   * e cai em "<chave>" (com {n}) nos demais casos.
   */
  count(key: string, n: number): string {
    const variant = n === 0 ? `${key}.zero` : n === 1 ? `${key}.um` : null;
    const chosen = variant && variant in PT_BR ? variant : key;
    return this.t(chosen, { n });
  }

  date(value: string | Date, style: 'short' | 'medium' = 'short'): string {
    return new Intl.DateTimeFormat(this.language(), { dateStyle: style, timeStyle: 'short' }).format(new Date(value));
  }

  /** "24 de dez." / "Dec 24": para listas, sem hora. */
  day(value: string | Date): string {
    return new Intl.DateTimeFormat(this.language(), { day: 'numeric', month: 'short' }).format(new Date(value));
  }

  /** Carimbo de registro: hora se for hoje, dia/mês nos outros casos. */
  stamp(value: string | Date): string {
    const date = new Date(value);
    if (date.toDateString() === new Date().toDateString()) {
      return this.time(date);
    }
    return new Intl.DateTimeFormat(this.language(), { day: '2-digit', month: '2-digit' }).format(date);
  }

  /** Só a hora, para registros do dia. */
  time(value: string | Date): string {
    return new Intl.DateTimeFormat(this.language(), { hour: '2-digit', minute: '2-digit' }).format(new Date(value));
  }
}

@Pipe({ name: 't', pure: false })
export class TranslatePipe implements PipeTransform {
  private readonly i18n = inject(I18n);

  transform(key: TranslationKey | (string & {}), params?: Record<string, string | number>): string {
    return this.i18n.t(key, params);
  }
}
