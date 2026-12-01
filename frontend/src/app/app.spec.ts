import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';
import { I18nService } from './core/i18n/i18n.service';
import { CookieConsentService } from './core/services/cookie-consent.service';

describe('App', () => {
  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideRouter([])],
    }).compileComponents();
  });

  afterEach(() => {
    localStorage.clear();
  });

  it('should create the app', () => {
    const fixture = TestBed.createComponent(App);
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('should render navigation shell, footer legal links, and SVG icons instead of emojis', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    fixture.detectChanges();
    const compiled = fixture.nativeElement as HTMLElement;

    expect(compiled.querySelector('.app-brand__name')?.textContent).toContain('MrMind');
    expect(compiled.querySelector('a.skip-link')?.getAttribute('href')).toBe('#main-content');

    const footerLinks = Array.from(compiled.querySelectorAll('.app-footer a')).map((a) =>
      a.getAttribute('href')
    );
    expect(footerLinks).toContain('/privacidade');
    expect(footerLinks).toContain('/cookies');
    expect(footerLinks).toContain('/termos');

    // Verify vector icons are rendered
    expect(compiled.querySelectorAll('app-icon svg').length).toBeGreaterThan(0);
  });

  it('should toggle mobile menu open/close and close on nav click', () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    const compiled = fixture.nativeElement as HTMLElement;

    const menuBtn = compiled.querySelector('.app-menu-toggle') as HTMLButtonElement;
    const nav = compiled.querySelector('#primary-nav') as HTMLElement;
    expect(menuBtn.getAttribute('aria-expanded')).toBe('false');
    expect(nav.classList.contains('is-open')).toBe(false);

    menuBtn.click();
    fixture.detectChanges();
    expect(menuBtn.getAttribute('aria-expanded')).toBe('true');
    expect(nav.classList.contains('is-open')).toBe(true);

    const exploreLink = nav.querySelector('a[href="/"]') as HTMLAnchorElement;
    exploreLink.click();
    fixture.detectChanges();
    expect(menuBtn.getAttribute('aria-expanded')).toBe('false');
    expect(nav.classList.contains('is-open')).toBe(false);
  });

  it('should open cookie preferences modal from footer button', () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    const compiled = fixture.nativeElement as HTMLElement;
    const consentService = TestBed.inject(CookieConsentService);

    expect(consentService.preferencesDialogOpen()).toBe(false);
    const manageBtn = compiled.querySelector('.app-footer button') as HTMLButtonElement;
    manageBtn.click();
    fixture.detectChanges();

    expect(consentService.preferencesDialogOpen()).toBe(true);
  });

  it('should switch UI text live across pt, en, es, fr, zh, and ja via the language selector', () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const select = compiled.querySelector('#ui-locale-select') as HTMLSelectElement;
    expect(select).toBeTruthy();
    expect(select.options.length).toBe(6);

    const expectedExploreLabels: Record<string, string> = {
      pt: 'Explorar',
      en: 'Explore',
      es: 'Explorar',
      fr: 'Explorer',
      zh: '探索',
      ja: '探索',
    };

    const expectedSubmitLabels: Record<string, string> = {
      pt: 'Submeter ideia',
      en: 'Submit idea',
      es: 'Enviar idea',
      fr: 'Soumettre une idée',
      zh: '提交创意',
      ja: 'アイデアを投稿',
    };

    const i18n = TestBed.inject(I18nService);
    for (const code of ['en', 'es', 'fr', 'zh', 'ja', 'pt'] as const) {
      select.value = code;
      select.dispatchEvent(new Event('change'));
      fixture.detectChanges();

      expect(i18n.locale()).toBe(code);
      expect(compiled.textContent).toContain(expectedExploreLabels[code]);
      expect(compiled.textContent).toContain(expectedSubmitLabels[code]);
    }
  });
});
