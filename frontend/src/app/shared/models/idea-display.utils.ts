import { UiLocale } from '../../core/i18n/i18n.types';
import { CurationStatus, OpportunityType, SourceType } from './idea.model';

export interface SelectOption<T extends string = string> {
  readonly value: T;
  readonly label: string;
}

export const WORLD_LANGUAGE_CODES: readonly string[] = [
  'pt',
  'pt-br',
  'en',
  'es',
  'fr',
  'de',
  'it',
  'nl',
  'pl',
  'ro',
  'ca',
  'gl',
  'sv',
  'da',
  'no',
  'fi',
  'cs',
  'sk',
  'hu',
  'hr',
  'sr',
  'bg',
  'uk',
  'ru',
  'el',
  'tr',
  'ar',
  'he',
  'fa',
  'ur',
  'hi',
  'bn',
  'ta',
  'te',
  'ja',
  'ko',
  'zh',
  'zh-hans',
  'zh-hant',
  'th',
  'vi',
  'id',
  'ms',
  'tl',
  'sw',
  'ka',
  'hy',
  'am',
];

const FALLBACK_PORTUGUESE_LABELS: Record<string, string> = {
  pt: 'Português (PT)',
  'pt-br': 'Português do Brasil (PT-BR)',
  en: 'Inglês — English (EN)',
  es: 'Espanhol — Español (ES)',
  fr: 'Francês — Français (FR)',
  de: 'Alemão — Deutsch (DE)',
  it: 'Italiano (IT)',
  nl: 'Neerlandês — Nederlands (NL)',
  pl: 'Polaco — Polski (PL)',
  ro: 'Romeno — Română (RO)',
  ca: 'Catalão — Català (CA)',
  gl: 'Galego (GL)',
  sv: 'Sueco — Svenska (SV)',
  da: 'Dinamarquês — Dansk (DA)',
  no: 'Norueguês — Norsk (NO)',
  fi: 'Finlandês — Suomi (FI)',
  cs: 'Checo — Čeština (CS)',
  sk: 'Eslovaco — Slovenčina (SK)',
  hu: 'Húngaro — Magyar (HU)',
  hr: 'Croata — Hrvatski (HR)',
  sr: 'Sérvio — Српски (SR)',
  bg: 'Búlgaro — Български (BG)',
  uk: 'Ucraniano — Українська (UK)',
  ru: 'Russo — Русский (RU)',
  el: 'Grego — Ελληνικά (EL)',
  tr: 'Turco — Türkçe (TR)',
  ar: 'Árabe — العربية (AR)',
  he: 'Hebraico — עברית (HE)',
  fa: 'Persa — فارسی (FA)',
  ur: 'Urdu — اردو (UR)',
  hi: 'Hindi — हिन्दी (HI)',
  bn: 'Bengali — বাংলা (BN)',
  ta: 'Tâmil — தமிழ் (TA)',
  te: 'Telugu — తెలుగు (TE)',
  ja: 'Japonês — 日本語 (JA)',
  ko: 'Coreano — 한국어 (KO)',
  zh: 'Chinês — 中文 (ZH)',
  'zh-hans': 'Chinês Simplificado (ZH-HANS)',
  'zh-hant': 'Chinês Tradicional (ZH-HANT)',
  th: 'Tailandês — ไทย (TH)',
  vi: 'Vietnamita — Tiếng Việt (VI)',
  id: 'Indonésio — Bahasa Indonesia (ID)',
  ms: 'Malaio — Bahasa Melayu (MS)',
  tl: 'Tagalo / Filipino (TL)',
  sw: 'Suaíli — Kiswahili (SW)',
  ka: 'Georgiano — ქართული (KA)',
  hy: 'Arménio — Հայերեն (HY)',
  am: 'Amárico — አማርኛ (AM)',
};

export const OPPORTUNITY_TYPE_VALUES: readonly OpportunityType[] = [
  'Site',
  'YouTubeNiche',
  'WorkModel',
  'RisingField',
  'InternationalAdaptation',
];

export const CURATION_STATUS_VALUES: readonly CurationStatus[] = [
  'PendingReview',
  'Curated',
  'Duplicate',
  'Rejected',
  'Archived',
];

export const OPPORTUNITY_TYPE_OPTIONS: readonly SelectOption<OpportunityType>[] =
  OPPORTUNITY_TYPE_VALUES.map((value) => ({ value, label: value }));

export const CURATION_STATUS_OPTIONS: readonly SelectOption<CurationStatus>[] =
  CURATION_STATUS_VALUES.map((value) => ({ value, label: value }));

export const LANGUAGE_OPTIONS: readonly SelectOption[] = getLanguageOptions('pt');

const displayNamesCache = new Map<string, Intl.DisplayNames | null>();

function getDisplayNamesForLocale(uiLocale: UiLocale): Intl.DisplayNames | null {
  if (typeof Intl === 'undefined' || !('DisplayNames' in Intl)) {
    return null;
  }

  if (!displayNamesCache.has(uiLocale)) {
    try {
      displayNamesCache.set(uiLocale, new Intl.DisplayNames([uiLocale], { type: 'language' }));
    } catch {
      displayNamesCache.set(uiLocale, null);
    }
  }

  return displayNamesCache.get(uiLocale) ?? null;
}

export function getLanguageOptions(uiLocale: UiLocale = 'pt'): readonly SelectOption[] {
  return WORLD_LANGUAGE_CODES.map((code) => ({
    value: code,
    label: getLanguageLabel(code, uiLocale),
  }));
}

export function getLanguageLabel(code: string, uiLocale: UiLocale = 'pt'): string {
  const normalized = (code || '').trim().toLowerCase();
  if (!normalized) {
    return '—';
  }

  if (uiLocale === 'pt' && FALLBACK_PORTUGUESE_LABELS[normalized]) {
    return FALLBACK_PORTUGUESE_LABELS[normalized];
  }

  try {
    const resolved = getDisplayNamesForLocale(uiLocale)?.of(normalized);
    if (resolved && resolved.toLowerCase() !== normalized) {
      const capitalized = resolved.charAt(0).toUpperCase() + resolved.slice(1);
      return `${capitalized} (${normalized.toUpperCase()})`;
    }
  } catch {
    // Ignore unsupported BCP-47 tags and fall back to uppercase ISO code.
  }

  return FALLBACK_PORTUGUESE_LABELS[normalized] ?? normalized.toUpperCase();
}

export function getOriginDisplay(sourceType: SourceType): {
  readonly dataOrigin: 'Human' | 'Radar';
  readonly labelKey: string;
} {
  return sourceType === 'Agent'
    ? { dataOrigin: 'Radar', labelKey: 'origin.radar' }
    : { dataOrigin: 'Human', labelKey: 'origin.human' };
}

export function getTrendDisplay(score: number): {
  readonly level: 'high' | 'medium' | 'low';
  readonly percent: string;
  readonly formatted: string;
} {
  const clamped = Math.min(10, Math.max(0, Number.isFinite(score) ? score : 0));
  const level: 'high' | 'medium' | 'low' =
    clamped >= 7.5 ? 'high' : clamped >= 5 ? 'medium' : 'low';

  return {
    level,
    percent: `${Math.round(clamped * 10)}%`,
    formatted: `${clamped.toFixed(1)}/10`,
  };
}

export function formatLanguagePair(originalLanguage: string, workingLanguage: string): string {
  const orig = (originalLanguage || '').trim().toUpperCase();
  const work = (workingLanguage || '').trim().toUpperCase();

  if (!orig && !work) {
    return '—';
  }
  if (!work || orig === work) {
    return orig || work;
  }
  return `${orig} → ${work}`;
}
