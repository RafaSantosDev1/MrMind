import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { CookieConsentService } from '../../core/services/cookie-consent.service';
import { ToastService } from '../../core/services/toast.service';
import { CookieBannerComponent } from './cookie-banner.component';

describe('CookieBannerComponent', () => {
  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [CookieBannerComponent],
      providers: [provideRouter([])],
    }).compileComponents();
  });

  afterEach(() => {
    localStorage.clear();
  });

  it('should block non-essential analytics until user clicks Accept all', () => {
    const fixture = TestBed.createComponent(CookieBannerComponent);
    fixture.detectChanges();

    const consent = TestBed.inject(CookieConsentService);
    const toast = TestBed.inject(ToastService);
    const el = fixture.nativeElement as HTMLElement;

    expect(consent.showBanner()).toBe(true);
    expect(consent.canUseAnalytics()).toBe(false);
    expect(el.querySelector('.cookie-banner')).toBeTruthy();

    const acceptBtn = Array.from(el.querySelectorAll<HTMLButtonElement>('.cookie-banner button')).find(
      (btn) => btn.textContent?.includes('Aceitar todos')
    );
    expect(acceptBtn).toBeTruthy();
    acceptBtn!.click();
    fixture.detectChanges();

    expect(consent.showBanner()).toBe(false);
    expect(consent.canUseAnalytics()).toBe(true);
    expect(consent.canUseOptionalPreferences()).toBe(true);
    expect(el.querySelector('.cookie-banner')).toBeNull();
    expect(toast.toasts().length).toBeGreaterThan(0);
  });

  it('should allow rejecting non-essential cookies and keep analytics disabled', () => {
    const fixture = TestBed.createComponent(CookieBannerComponent);
    fixture.detectChanges();

    const consent = TestBed.inject(CookieConsentService);
    const el = fixture.nativeElement as HTMLElement;

    const rejectBtn = Array.from(el.querySelectorAll<HTMLButtonElement>('.cookie-banner button')).find(
      (btn) => btn.textContent?.includes('Rejeitar não essenciais')
    );
    rejectBtn!.click();
    fixture.detectChanges();

    expect(consent.state().decided).toBe(true);
    expect(consent.state().essential).toBe(true);
    expect(consent.canUseAnalytics()).toBe(false);
    expect(consent.canUseOptionalPreferences()).toBe(false);
  });

  it('should open preferences dialog and save granular choices', () => {
    const fixture = TestBed.createComponent(CookieBannerComponent);
    fixture.detectChanges();

    const consent = TestBed.inject(CookieConsentService);
    const el = fixture.nativeElement as HTMLElement;

    const manageBtn = Array.from(el.querySelectorAll<HTMLButtonElement>('.cookie-banner button')).find(
      (btn) => btn.textContent?.includes('Gerir preferências')
    );
    manageBtn!.click();
    fixture.detectChanges();

    expect(consent.preferencesDialogOpen()).toBe(true);
    const checkboxes = el.querySelectorAll<HTMLInputElement>('dialog input[type="checkbox"]');
    expect(checkboxes.length).toBe(2);

    checkboxes[0].checked = true;
    checkboxes[0].dispatchEvent(new Event('change'));
    checkboxes[1].checked = false;
    checkboxes[1].dispatchEvent(new Event('change'));
    fixture.detectChanges();

    const saveBtn = Array.from(el.querySelectorAll<HTMLButtonElement>('dialog button')).find((b) =>
      b.textContent?.includes('Guardar preferências')
    );
    saveBtn!.click();
    fixture.detectChanges();

    expect(consent.preferencesDialogOpen()).toBe(false);
    expect(consent.canUseOptionalPreferences()).toBe(true);
    expect(consent.canUseAnalytics()).toBe(false);
  });
});
