import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { IconComponent } from '../../shared/ui/icon/icon.component';

@Component({
  selector: 'app-privacy-page',
  imports: [RouterLink, TranslatePipe, IconComponent],
  template: `
    <section class="legal-page" aria-labelledby="privacy-heading">
      <nav aria-label="Navegação">
        <a class="btn btn--ghost btn--sm" routerLink="/">
          <app-icon name="arrow-left" [size]="16" />
          {{ 'legal.backToArchive' | t }}
        </a>
      </nav>

      <header class="editorial-header">
        <div class="editorial-header__content">
          <span class="editorial-header__eyebrow">RGPD · EU / PT</span>
          <h1 id="privacy-heading" class="editorial-title">{{ 'legal.privacyTitle' | t }}</h1>
          <p class="editorial-header__subtitle">{{ 'legal.privacySubtitle' | t }}</p>
          <p class="text-caption">{{ 'legal.lastUpdated' | t }}</p>
        </div>
      </header>

      <article class="legal-card">
        <h2>{{ 'legal.privacyDataTitle' | t }}</h2>
        <p>{{ 'legal.privacyDataBody' | t }}</p>
      </article>

      <article class="legal-card">
        <h2>{{ 'legal.privacyPurposeTitle' | t }}</h2>
        <ul class="legal-list">
          @for (item of i18n.dictionary().legal.privacyPurposeItems; track $index) {
            <li>{{ item }}</li>
          }
        </ul>
      </article>

      <article class="legal-card">
        <h2>{{ 'legal.privacyProcessorsTitle' | t }}</h2>
        <p>{{ 'legal.privacyProcessorsBody' | t }}</p>
      </article>

      <article class="legal-card">
        <h2>{{ 'legal.privacyRetentionTitle' | t }}</h2>
        <p>{{ 'legal.privacyRetentionBody' | t }}</p>
      </article>

      <article class="legal-card">
        <h2>{{ 'legal.privacyRightsTitle' | t }}</h2>
        <ul class="legal-list">
          @for (item of i18n.dictionary().legal.privacyRightsItems; track $index) {
            <li>{{ item }}</li>
          }
        </ul>
      </article>

      <article class="legal-card">
        <h2>{{ 'legal.privacyContactTitle' | t }}</h2>
        <p>{{ 'legal.privacyContactBody' | t }}</p>
      </article>
    </section>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PrivacyPageComponent {
  protected readonly i18n = inject(I18nService);
}
