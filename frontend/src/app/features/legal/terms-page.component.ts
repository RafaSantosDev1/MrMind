import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { IconComponent } from '../../shared/ui/icon/icon.component';

@Component({
  selector: 'app-terms-page',
  imports: [RouterLink, TranslatePipe, IconComponent],
  template: `
    <section class="legal-page" aria-labelledby="terms-heading">
      <nav aria-label="Navegação">
        <a class="btn btn--ghost btn--sm" routerLink="/">
          <app-icon name="arrow-left" [size]="16" />
          {{ 'legal.backToArchive' | t }}
        </a>
      </nav>

      <header class="editorial-header">
        <div class="editorial-header__content">
          <span class="editorial-header__eyebrow">MrMind · Legal</span>
          <h1 id="terms-heading" class="editorial-title">{{ 'legal.termsTitle' | t }}</h1>
          <p class="editorial-header__subtitle">{{ 'legal.termsSubtitle' | t }}</p>
          <p class="text-caption">{{ 'legal.lastUpdated' | t }}</p>
        </div>
      </header>

      <article class="legal-card">
        <h2>{{ 'legal.termsScopeTitle' | t }}</h2>
        <p>{{ 'legal.termsScopeBody' | t }}</p>
      </article>

      <article class="legal-card">
        <h2>{{ 'legal.termsRulesTitle' | t }}</h2>
        <ul class="legal-list">
          @for (item of i18n.dictionary().legal.termsRulesItems; track $index) {
            <li>{{ item }}</li>
          }
        </ul>
      </article>

      <article class="legal-card">
        <h2>{{ 'legal.termsCurationTitle' | t }}</h2>
        <p>{{ 'legal.termsCurationBody' | t }}</p>
      </article>

      <article class="legal-card">
        <h2>{{ 'legal.termsLiabilityTitle' | t }}</h2>
        <p>{{ 'legal.termsLiabilityBody' | t }}</p>
      </article>
    </section>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TermsPageComponent {
  protected readonly i18n = inject(I18nService);
}
