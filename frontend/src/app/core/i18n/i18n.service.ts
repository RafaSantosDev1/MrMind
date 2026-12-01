import { DOCUMENT } from '@angular/common';
import { computed, inject, Injectable, signal } from '@angular/core';
import { TranslationDictionary, UI_LOCALE_OPTIONS, UiLocale } from './i18n.types';
import { EN_TRANSLATIONS } from './locales/en';
import { ES_TRANSLATIONS } from './locales/es';
import { FR_TRANSLATIONS } from './locales/fr';
import { JA_TRANSLATIONS } from './locales/ja';
import { PT_TRANSLATIONS } from './locales/pt';
import { ZH_TRANSLATIONS } from './locales/zh';

const STORAGE_KEY = 'mrmind.ui.locale';

const TRANSLATIONS: Record<UiLocale, TranslationDictionary> = {
  pt: PT_TRANSLATIONS,
  en: EN_TRANSLATIONS,
  es: ES_TRANSLATIONS,
  fr: FR_TRANSLATIONS,
  zh: ZH_TRANSLATIONS,
  ja: JA_TRANSLATIONS,
};

@Injectable({
  providedIn: 'root',
})
export class I18nService {
  private readonly document = inject(DOCUMENT, { optional: true });

  readonly options = UI_LOCALE_OPTIONS;
  readonly locale = signal<UiLocale>(this.resolveInitialLocale());
  readonly dictionary = computed<TranslationDictionary>(() => TRANSLATIONS[this.locale()]);

  constructor() {
    this.syncDocumentMetadata(this.locale());
  }

  setLocale(nextLocale: string): void {
    const normalized = this.normalizeSupportedLocale(nextLocale);
    if (!normalized) {
      return;
    }

    this.locale.set(normalized);
    this.persistLocale(normalized);
    this.syncDocumentMetadata(normalized);
  }

  t(key: string, params?: Readonly<Record<string, string | number>>): string {
    const dict = this.dictionary() as unknown as Record<string, unknown>;
    const value = this.lookup(dict, key) ?? this.lookup(PT_TRANSLATIONS as unknown as Record<string, unknown>, key) ?? key;

    if (!params) {
      return value;
    }

    return value.replace(/\{\{(\w+)\}\}/g, (_, paramName: string) => {
      const replacement = params[paramName];
      return replacement !== undefined && replacement !== null ? String(replacement) : '';
    });
  }

  private resolveInitialLocale(): UiLocale {
    if (typeof localStorage !== 'undefined') {
      try {
        const stored = localStorage.getItem(STORAGE_KEY);
        const supported = stored ? this.normalizeSupportedLocale(stored) : null;
        if (supported) {
          return supported;
        }
      } catch {
        // Ignore storage errors in restricted environments.
      }
    }

    return 'pt';
  }

  private normalizeSupportedLocale(raw: string): UiLocale | null {
    const lower = (raw || '').trim().toLowerCase();
    if (lower === 'pt' || lower.startsWith('pt-')) return 'pt';
    if (lower === 'en' || lower.startsWith('en-')) return 'en';
    if (lower === 'es' || lower.startsWith('es-')) return 'es';
    if (lower === 'fr' || lower.startsWith('fr-')) return 'fr';
    if (lower === 'zh' || lower.startsWith('zh-')) return 'zh';
    if (lower === 'ja' || lower.startsWith('ja-')) return 'ja';
    return null;
  }

  private persistLocale(locale: UiLocale): void {
    if (typeof localStorage === 'undefined') {
      return;
    }
    try {
      localStorage.setItem(STORAGE_KEY, locale);
    } catch {
      // Ignore storage quota/privacy restrictions.
    }
  }

  private syncDocumentMetadata(locale: UiLocale): void {
    if (!this.document) {
      return;
    }
    if (this.document.documentElement) {
      this.document.documentElement.lang = locale;
    }
    this.document.title = TRANSLATIONS[locale].app.pageTitle;
  }

  private lookup(root: Record<string, unknown>, path: string): string | null {
    let current: unknown = root;
    for (const segment of path.split('.')) {
      if (typeof current !== 'object' || current === null || !(segment in current)) {
        return null;
      }
      current = (current as Record<string, unknown>)[segment];
    }
    return typeof current === 'string' ? current : null;
  }
}
