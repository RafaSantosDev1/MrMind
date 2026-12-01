import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { CookieConsentService } from '../../core/services/cookie-consent.service';
import { CookiesPageComponent } from './cookies-page.component';
import { PrivacyPageComponent } from './privacy-page.component';
import { TermsPageComponent } from './terms-page.component';

describe('Legal Pages (GDPR)', () => {
  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [PrivacyPageComponent, CookiesPageComponent, TermsPageComponent],
      providers: [provideRouter([])],
    }).compileComponents();
  });

  it('should render Privacy Policy (/privacidade) with GDPR rights and CNPD reference', () => {
    const fixture = TestBed.createComponent(PrivacyPageComponent);
    fixture.detectChanges();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Política de Privacidade (RGPD)');
    expect(text).toContain('CNPD');
  });

  it('should render Cookies Policy (/cookies) and trigger cookie preferences dialog on click', () => {
    const fixture = TestBed.createComponent(CookiesPageComponent);
    fixture.detectChanges();
    const consent = TestBed.inject(CookieConsentService);
    const el = fixture.nativeElement as HTMLElement;

    expect(el.textContent).toContain('Política de Cookies');
    const btn = el.querySelector('button.btn--primary') as HTMLButtonElement;
    btn.click();
    expect(consent.preferencesDialogOpen()).toBe(true);
  });

  it('should render Terms of Use (/termos) with submission and liability clauses', () => {
    const fixture = TestBed.createComponent(TermsPageComponent);
    fixture.detectChanges();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Termos de Utilização');
    expect(text).toContain('HTTP 429');
  });
});
