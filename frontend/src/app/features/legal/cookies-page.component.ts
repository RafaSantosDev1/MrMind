import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { CookieConsentService } from '../../core/services/cookie-consent.service';
import { IconComponent } from '../../shared/ui/icon/icon.component';

@Component({
  selector: 'app-cookies-page',
  imports: [RouterLink, TranslatePipe, IconComponent],
  template: `
    <section class="legal-page" aria-labelledby="cookies-heading">
      <nav aria-label="Navegação">
        <a class="btn btn--ghost btn--sm" routerLink="/">
          <app-icon name="arrow-left" [size]="16" />
          {{ 'legal.backToArchive' | t }}
        </a>
      </nav>

      <header class="editorial-header">
        <div class="editorial-header__content">
          <span class="editorial-header__eyebrow">ePrivacy · RGPD</span>
          <h1 id="cookies-heading" class="editorial-title">{{ 'legal.cookiesTitle' | t }}</h1>
          <p class="editorial-header__subtitle">{{ 'legal.cookiesSubtitle' | t }}</p>
          <p class="text-caption">{{ 'legal.lastUpdated' | t }}</p>
        </div>
      </header>

      <article class="legal-card">
        <h2>{{ 'legal.cookiesWhatTitle' | t }}</h2>
        <p>{{ 'legal.cookiesWhatBody' | t }}</p>
      </article>

      <article class="legal-card">
        <h2>{{ 'legal.cookiesCategoriesTitle' | t }}</h2>

        <div class="cookie-pref-row">
          <div class="cookie-pref-row__info">
            <span class="cookie-pref-row__title">{{ 'cookiesBanner.essentialTitle' | t }}</span>
            <span class="cookie-pref-row__desc">{{ 'cookiesBanner.essentialDesc' | t }}</span>
          </div>
          <span class="badge badge-status" data-status="Curated">
            {{ 'cookiesBanner.alwaysActive' | t }}
          </span>
        </div>

        <div class="cookie-pref-row">
          <div class="cookie-pref-row__info">
            <span class="cookie-pref-row__title">{{ 'cookiesBanner.preferencesTitle' | t }}</span>
            <span class="cookie-pref-row__desc">{{ 'cookiesBanner.preferencesDesc' | t }}</span>
          </div>
          <span class="mono-meta">
            {{ cookieConsent.state().preferences ? 'ON' : 'OFF' }}
          </span>
        </div>

        <div class="cookie-pref-row">
          <div class="cookie-pref-row__info">
            <span class="cookie-pref-row__title">{{ 'cookiesBanner.analyticsTitle' | t }}</span>
            <span class="cookie-pref-row__desc">{{ 'cookiesBanner.analyticsDesc' | t }}</span>
          </div>
          <span class="mono-meta">
            {{ cookieConsent.state().analytics ? 'ON' : 'OFF' }}
          </span>
        </div>

        <p>{{ 'legal.cookiesScriptRule' | t }}</p>

        <div>
          <button
            type="button"
            class="btn btn--primary btn--sm"
            (click)="cookieConsent.openPreferences()"
          >
            <app-icon name="sliders-horizontal" [size]="16" />
            {{ 'legal.cookiesManageButton' | t }}
          </button>
        </div>
      </article>
    </section>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CookiesPageComponent {
  protected readonly cookieConsent = inject(CookieConsentService);
}
