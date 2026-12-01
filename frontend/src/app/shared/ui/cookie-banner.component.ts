import {
  ChangeDetectionStrategy,
  Component,
  effect,
  ElementRef,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { CookieConsentService } from '../../core/services/cookie-consent.service';
import { ToastService } from '../../core/services/toast.service';
import { IconComponent } from './icon/icon.component';

@Component({
  selector: 'app-cookie-banner',
  imports: [RouterLink, TranslatePipe, IconComponent],
  template: `
    @if (cookieConsent.showBanner()) {
      <aside class="cookie-banner" role="region" [attr.aria-label]="'cookiesBanner.title' | t">
        <div class="cookie-banner__content">
          <app-icon name="cookie" [size]="20" />
          <div>
            <h2 class="cookie-banner__title">{{ 'cookiesBanner.title' | t }}</h2>
            <p class="cookie-banner__text">
              {{ 'cookiesBanner.description' | t }}
              <a routerLink="/cookies">{{ 'footer.cookies' | t }}</a>
            </p>
          </div>
        </div>

        <div class="cookie-banner__actions">
          <button
            type="button"
            class="btn btn--ghost btn--sm"
            (click)="openPreferencesModal()"
          >
            <app-icon name="sliders-horizontal" [size]="16" />
            {{ 'cookiesBanner.managePreferences' | t }}
          </button>
          <button
            type="button"
            class="btn btn--secondary btn--sm"
            (click)="onRejectNonEssential()"
          >
            {{ 'cookiesBanner.rejectNonEssential' | t }}
          </button>
          <button
            type="button"
            class="btn btn--primary btn--sm"
            (click)="onAcceptAll()"
          >
            {{ 'cookiesBanner.acceptAll' | t }}
          </button>
        </div>
      </aside>
    }

    <dialog
      #preferencesDialog
      class="editorial-dialog"
      aria-labelledby="cookie-dialog-title"
      (close)="onDialogClose()"
    >
      <div class="editorial-dialog__frame">
        <header class="editorial-dialog__header">
          <h1 id="cookie-dialog-title" class="text-heading">
            {{ 'cookiesBanner.modalTitle' | t }}
          </h1>
          <button
            type="button"
            class="btn btn--ghost btn--icon btn--sm"
            [attr.aria-label]="'cookiesBanner.close' | t"
            (click)="cookieConsent.closePreferences()"
          >
            <app-icon name="x" [size]="16" />
          </button>
        </header>

        <div class="editorial-dialog__body">
          <p class="text-body">{{ 'cookiesBanner.modalIntro' | t }}</p>

          <div class="cookie-pref-row">
            <div class="cookie-pref-row__info">
              <span class="cookie-pref-row__title">{{ 'cookiesBanner.essentialTitle' | t }}</span>
              <span class="cookie-pref-row__desc">{{ 'cookiesBanner.essentialDesc' | t }}</span>
            </div>
            <span class="badge badge-status" data-status="Curated">
              {{ 'cookiesBanner.alwaysActive' | t }}
            </span>
          </div>

          <label class="cookie-pref-row">
            <div class="cookie-pref-row__info">
              <span class="cookie-pref-row__title">{{ 'cookiesBanner.preferencesTitle' | t }}</span>
              <span class="cookie-pref-row__desc">{{ 'cookiesBanner.preferencesDesc' | t }}</span>
            </div>
            <input
              type="checkbox"
              [checked]="draftPreferences()"
              (change)="draftPreferences.set($any($event.target).checked)"
            />
          </label>

          <label class="cookie-pref-row">
            <div class="cookie-pref-row__info">
              <span class="cookie-pref-row__title">{{ 'cookiesBanner.analyticsTitle' | t }}</span>
              <span class="cookie-pref-row__desc">{{ 'cookiesBanner.analyticsDesc' | t }}</span>
            </div>
            <input
              type="checkbox"
              [checked]="draftAnalytics()"
              (change)="draftAnalytics.set($any($event.target).checked)"
            />
          </label>
        </div>

        <footer class="editorial-dialog__footer">
          <button
            type="button"
            class="btn btn--secondary btn--sm"
            (click)="onRejectNonEssential()"
          >
            {{ 'cookiesBanner.rejectNonEssential' | t }}
          </button>
          <button
            type="button"
            class="btn btn--primary btn--sm"
            (click)="onSaveCustomPreferences()"
          >
            {{ 'cookiesBanner.savePreferences' | t }}
          </button>
        </footer>
      </div>
    </dialog>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CookieBannerComponent {
  protected readonly cookieConsent = inject(CookieConsentService);
  private readonly toastService = inject(ToastService);
  private readonly i18n = inject(I18nService);

  private readonly dialogRef = viewChild<ElementRef<HTMLDialogElement>>('preferencesDialog');

  readonly draftPreferences = signal(this.cookieConsent.state().preferences);
  readonly draftAnalytics = signal(this.cookieConsent.state().analytics);

  constructor() {
    effect(() => {
      const isOpen = this.cookieConsent.preferencesDialogOpen();
      const dialog = this.dialogRef()?.nativeElement;
      if (!dialog) {
        return;
      }

      if (isOpen) {
        this.draftPreferences.set(this.cookieConsent.state().preferences);
        this.draftAnalytics.set(this.cookieConsent.state().analytics);
        if (!dialog.open) {
          if (typeof dialog.showModal === 'function') {
            dialog.showModal();
          } else {
            dialog.setAttribute('open', '');
          }
        }
      } else if (dialog.open || dialog.hasAttribute('open')) {
        if (typeof dialog.close === 'function') {
          dialog.close();
        } else {
          dialog.removeAttribute('open');
        }
      }
    });
  }

  openPreferencesModal(): void {
    this.cookieConsent.openPreferences();
  }

  onAcceptAll(): void {
    this.cookieConsent.acceptAll();
    this.toastService.success(this.i18n.t('cookiesBanner.savedToast'));
  }

  onRejectNonEssential(): void {
    this.cookieConsent.rejectNonEssential();
    this.toastService.success(this.i18n.t('cookiesBanner.savedToast'));
  }

  onSaveCustomPreferences(): void {
    this.cookieConsent.savePreferences(this.draftPreferences(), this.draftAnalytics());
    this.toastService.success(this.i18n.t('cookiesBanner.savedToast'));
  }

  onDialogClose(): void {
    const dialog = this.dialogRef()?.nativeElement;
    if (dialog) {
      dialog.returnValue = '';
    }
    if (this.cookieConsent.preferencesDialogOpen()) {
      this.cookieConsent.closePreferences();
    }
  }
}
