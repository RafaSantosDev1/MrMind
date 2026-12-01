import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { API_BASE_URL } from '../../core/config/api.config';
import { apiHttpInterceptor } from '../../core/interceptors/api-http.interceptor';
import { IdeaDetail } from '../../shared/models/idea.model';
import { SubmitIdeaPageComponent } from './submit-idea-page.component';

describe('SubmitIdeaPageComponent', () => {
  let httpMock: HttpTestingController;
  const baseUrl = 'http://localhost:5050';

  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [SubmitIdeaPageComponent],
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([apiHttpInterceptor])),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: baseUrl },
      ],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('should show validation errors on invalid submit without issuing HTTP request', () => {
    const fixture = TestBed.createComponent(SubmitIdeaPageComponent);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const rawContentTextarea = el.querySelector('#rawContent') as HTMLTextAreaElement;
    expect(rawContentTextarea.getAttribute('aria-invalid')).toBe('false');
    expect(rawContentTextarea.getAttribute('dir')).toBe('auto');

    fixture.componentInstance.form.controls.rawContent.setValue('curto');
    fixture.componentInstance.form.controls.referenceUrl.setValue('not-a-url');
    fixture.componentInstance.onSubmit();
    fixture.detectChanges();

    httpMock.expectNone(`${baseUrl}/api/v1/ideas/submissions`);

    expect(rawContentTextarea.getAttribute('aria-invalid')).toBe('true');
    const urlInput = el.querySelector('#referenceUrl') as HTMLInputElement;
    expect(urlInput.getAttribute('aria-invalid')).toBe('true');
    expect(el.textContent).toContain('pelo menos 10 caracteres');
    expect(el.textContent).toContain('http:// ou https://');
  });

  it('should submit multilingual idea (Spanish / Japanese) and display link to created idea', () => {
    const fixture = TestBed.createComponent(SubmitIdeaPageComponent);
    fixture.detectChanges();

    const multilingualText =
      'Servicio de suscripción de café artesanal japonés (日本のスペシャルティコーヒー定期便) adaptado al mercado ibérico.';

    fixture.componentInstance.form.setValue({
      rawContent: multilingualText,
      declaredLanguage: 'es',
      referenceUrl: 'https://example.com/coffee-club',
      authorNotes: 'Modelo de alta recorrência em Tóquio e Madrid.',
    });

    fixture.componentInstance.onSubmit();
    fixture.detectChanges();

    expect(fixture.componentInstance.submitting()).toBe(true);

    const req = httpMock.expectOne(`${baseUrl}/api/v1/ideas/submissions`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({
      rawContent: multilingualText,
      declaredLanguage: 'es',
      referenceUrl: 'https://example.com/coffee-club',
      authorNotes: 'Modelo de alta recorrência em Tóquio e Madrid.',
    });

    const createdResponse: IdeaDetail = {
      id: '99999999-9999-9999-9999-999999999999',
      title: 'Clube de subscrição de café artesanal japonês',
      normalizedSummary: 'Subscrição mensal com curadoria de torrefações japonesas.',
      originalLanguage: 'es',
      workingLanguage: 'pt',
      opportunityType: 'InternationalAdaptation',
      niche: 'Alimentação & Subscrições',
      tags: ['café', 'subscrição'],
      originCountry: 'JP',
      referenceUrl: 'https://example.com/coffee-club',
      sourceType: 'Human',
      status: 'PendingReview',
      potentialScore: 8.1,
      likeCount: 0,
      commentCount: 0,
      createdAt: '2026-12-01T12:00:00Z',
      originalTitle: null,
      originalContent: multilingualText,
      sourceIdentifier: 'human-web',
      validationScore: 7.0,
      duplicateOfIdeaId: null,
      updatedAt: '2026-12-01T12:00:00Z',
      translations: [],
      comments: [],
    };

    req.flush(createdResponse, { status: 201, statusText: 'Created' });
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(fixture.componentInstance.submitting()).toBe(false);
    expect(fixture.componentInstance.createdIdea()).toEqual(createdResponse);
    expect(el.textContent).toContain('Ideia submetida com sucesso:');
    expect(el.textContent).toContain('Clube de subscrição de café artesanal japonês');

    const detailLink = el.querySelector('a.btn.btn--primary');
    expect(detailLink?.textContent).toContain('Ver ideia criada');
    expect(detailLink?.getAttribute('href')).toContain(createdResponse.id);
  });

  it('should support 40+ languages in select and custom ISO language codes', () => {
    const fixture = TestBed.createComponent(SubmitIdeaPageComponent);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const selectEl = el.querySelector('#declaredLanguage') as HTMLSelectElement;
    expect(selectEl.options.length).toBeGreaterThanOrEqual(45);

    fixture.componentInstance.form.controls.rawContent.setValue(
      'Euskal Herriko nekazaritza-turismoa eta coworking guneak lotzen dituen plataforma.'
    );
    fixture.componentInstance.form.controls.declaredLanguage.setValue('__custom__');
    fixture.componentInstance.onDeclaredLanguageChange();
    fixture.detectChanges();

    const customInput = el.querySelector('#customDeclaredLanguage') as HTMLInputElement;
    expect(customInput).toBeTruthy();

    fixture.componentInstance.onCustomLanguageInput('1234!');
    fixture.componentInstance.onSubmit();
    fixture.detectChanges();
    httpMock.expectNone(`${baseUrl}/api/v1/ideas/submissions`);
    expect(el.textContent).toContain('código ISO válido');

    fixture.componentInstance.onCustomLanguageInput('EU');
    fixture.componentInstance.onSubmit();
    fixture.detectChanges();

    const req = httpMock.expectOne(`${baseUrl}/api/v1/ideas/submissions`);
    expect(req.request.body.declaredLanguage).toBe('eu');
    req.flush({
      id: '88888888-8888-8888-8888-888888888888',
      title: 'Plataforma de turismo rural e coworking no País Basco',
      normalizedSummary: 'Plataforma local.',
      originalLanguage: 'eu',
      workingLanguage: 'pt',
      opportunityType: 'Site',
      niche: 'remote-work',
      tags: ['coworking'],
      originCountry: 'ES',
      referenceUrl: null,
      sourceType: 'Human',
      status: 'PendingReview',
      potentialScore: 7.5,
      likeCount: 0,
      commentCount: 0,
      createdAt: '2026-12-01T12:00:00Z',
      originalTitle: null,
      originalContent:
        'Euskal Herriko nekazaritza-turismoa eta coworking guneak lotzen dituen plataforma.',
      sourceIdentifier: 'human-web',
      validationScore: 0,
      duplicateOfIdeaId: null,
      updatedAt: '2026-12-01T12:00:00Z',
      translations: [],
      comments: [],
    });
  });

  it('should render GDPR notice with links to Terms and Privacy and handle API failure cleanly', () => {
    const fixture = TestBed.createComponent(SubmitIdeaPageComponent);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const notice = el.querySelector('.legal-notice');
    expect(notice?.textContent).toContain('segredos comerciais');
    const links = Array.from(notice?.querySelectorAll('a') ?? []).map((a) =>
      a.getAttribute('href')
    );
    expect(links).toContain('/termos');
    expect(links).toContain('/privacidade');

    fixture.componentInstance.form.controls.rawContent.setValue(
      'Ideia válida de marketplace B2B para testes de erro de API.'
    );
    fixture.componentInstance.onSubmit();
    fixture.detectChanges();

    const req = httpMock.expectOne(`${baseUrl}/api/v1/ideas/submissions`);
    req.flush(
      { title: 'Too Many Requests', status: 429, detail: 'Rate limit exceeded.' },
      { status: 429, statusText: 'Too Many Requests' }
    );
    fixture.detectChanges();

    expect(fixture.componentInstance.submitting()).toBe(false);
    expect(el.querySelector('.inline-banner--error')?.textContent).toContain('Rate limit exceeded.');
  });
});
