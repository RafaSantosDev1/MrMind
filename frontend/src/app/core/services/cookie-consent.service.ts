import { computed, Injectable, signal } from '@angular/core';

export interface CookieConsentState {
  readonly decided: boolean;
  readonly essential: true;
  readonly preferences: boolean;
  readonly analytics: boolean;
  readonly updatedAt: string | null;
}

const CONSENT_STORAGE_KEY = 'mrmind.cookie.consent';

const DEFAULT_CONSENT: CookieConsentState = {
  decided: false,
  essential: true,
  preferences: false,
  analytics: false,
  updatedAt: null,
};

@Injectable({
  providedIn: 'root',
})
export class CookieConsentService {
  readonly state = signal<CookieConsentState>(this.loadInitialState());
  readonly preferencesDialogOpen = signal(false);

  readonly showBanner = computed(() => !this.state().decided);
  readonly canUseAnalytics = computed(() => this.state().decided && this.state().analytics);
  readonly canUseOptionalPreferences = computed(
    () => this.state().decided && this.state().preferences
  );

  acceptAll(): void {
    this.saveDecision({
      decided: true,
      essential: true,
      preferences: true,
      analytics: true,
      updatedAt: new Date().toISOString(),
    });
    this.preferencesDialogOpen.set(false);
  }

  rejectNonEssential(): void {
    this.saveDecision({
      decided: true,
      essential: true,
      preferences: false,
      analytics: false,
      updatedAt: new Date().toISOString(),
    });
    this.preferencesDialogOpen.set(false);
  }

  savePreferences(preferences: boolean, analytics: boolean): void {
    this.saveDecision({
      decided: true,
      essential: true,
      preferences,
      analytics,
      updatedAt: new Date().toISOString(),
    });
    this.preferencesDialogOpen.set(false);
  }

  openPreferences(): void {
    this.preferencesDialogOpen.set(true);
  }

  closePreferences(): void {
    this.preferencesDialogOpen.set(false);
  }

  private saveDecision(next: CookieConsentState): void {
    this.state.set(next);
    if (typeof localStorage === 'undefined') {
      return;
    }
    try {
      localStorage.setItem(CONSENT_STORAGE_KEY, JSON.stringify(next));
    } catch {
      // Ignore storage errors in privacy-restricted browsers.
    }
  }

  private loadInitialState(): CookieConsentState {
    if (typeof localStorage === 'undefined') {
      return DEFAULT_CONSENT;
    }
    try {
      const raw = localStorage.getItem(CONSENT_STORAGE_KEY);
      if (!raw) {
        return DEFAULT_CONSENT;
      }
      const parsed = JSON.parse(raw) as Partial<CookieConsentState>;
      if (typeof parsed !== 'object' || parsed === null) {
        return DEFAULT_CONSENT;
      }
      return {
        decided: Boolean(parsed.decided),
        essential: true,
        preferences: Boolean(parsed.preferences),
        analytics: Boolean(parsed.analytics),
        updatedAt: typeof parsed.updatedAt === 'string' ? parsed.updatedAt : null,
      };
    } catch {
      return DEFAULT_CONSENT;
    }
  }
}
