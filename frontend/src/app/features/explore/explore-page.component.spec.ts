import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { API_BASE_URL } from '../../core/config/api.config';
import { apiHttpInterceptor } from '../../core/interceptors/api-http.interceptor';
import { IdeaSummary, PagedResponse } from '../../shared/models/idea.model';
import { ExplorePageComponent } from './explore-page.component';

describe('ExplorePageComponent', () => {
  let httpMock: HttpTestingController;
  const baseUrl = 'http://localhost:5050';

  const sampleIdeas: readonly IdeaSummary[] = [
    {
      id: 'aaaa1111-1111-1111-1111-111111111111',
      title: 'Canal de micro-documentários sobre profissões rurais',
      normalizedSummary: 'Série documental curta focada em ofícios tradicionais com alto potencial de retenção.',
      originalLanguage: 'ja',
      workingLanguage: 'pt',
      opportunityType: 'YouTubeNiche',
      niche: 'Documentários',
      tags: ['youtube', 'storytelling', 'artes'],
      originCountry: 'JP',
      referenceUrl: null,
      sourceType: 'Agent',
      status: 'Curated',
      potentialScore: 8.4,
      likeCount: 5,
      commentCount: 2,
      createdAt: '2026-12-01T09:00:00Z',
    },
    {
      id: 'bbbb2222-2222-2222-2222-222222222222',
      title: 'Diretório de fornecedores locais de embalagens compostáveis',
      normalizedSummary: 'Catálogo pesquisável para pequenos restaurantes que procuram alternativas ecológicas.',
      originalLanguage: 'en',
      workingLanguage: 'pt',
      opportunityType: 'Site',
      niche: 'Sustentabilidade B2B',
      tags: ['diretório', 'embalagens', 'b2b', 'ecologia'],
      originCountry: 'US',
      referenceUrl: 'https://example.com/packaging',
      sourceType: 'Human',
      status: 'PendingReview',
      potentialScore: 7.2,
      likeCount: 10,
      commentCount: 0,
      createdAt: '2026-12-01T08:30:00Z',
    },
  ];

  const pagedReadyResponse: PagedResponse<IdeaSummary> = {
    items: sampleIdeas,
    page: 1,
    pageSize: 12,
    totalCount: 2,
    totalPages: 1,
    hasNext: false,
  };

  const emptyResponse: PagedResponse<IdeaSummary> = {
    items: [],
    page: 1,
    pageSize: 12,
    totalCount: 0,
    totalPages: 0,
    hasNext: false,
  };

  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [ExplorePageComponent],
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

  it('should render loading skeletons initially and transition to ready state', () => {
    const fixture = TestBed.createComponent(ExplorePageComponent);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelectorAll('.skeleton-card').length).toBeGreaterThan(0);
    expect(fixture.componentInstance.state().status).toBe('loading');

    const req = httpMock.expectOne((r) => r.url === `${baseUrl}/api/v1/ideas`);
    expect(req.request.headers.has('Accept-Language')).toBe(true);
    req.flush(pagedReadyResponse);
    fixture.detectChanges();

    expect(fixture.componentInstance.state().status).toBe('ready');
    expect(el.querySelectorAll('.skeleton-card').length).toBe(0);
    expect(el.querySelectorAll('app-idea-card').length).toBe(2);
    expect(el.textContent).toContain('Canal de micro-documentários');
    expect(el.textContent).toContain('Radar IA');
    expect(el.textContent).toContain('JA → PT');
    expect(el.textContent).toContain('+1');
  });

  it('should render empty state when API returns zero items', () => {
    const fixture = TestBed.createComponent(ExplorePageComponent);
    fixture.detectChanges();

    const req = httpMock.expectOne((r) => r.url === `${baseUrl}/api/v1/ideas`);
    req.flush(emptyResponse);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(fixture.componentInstance.state().status).toBe('empty');
    expect(el.querySelector('.state-panel')).toBeTruthy();
    expect(el.textContent).toContain('Nenhuma ideia encontrada');
  });

  it('should render error state with ProblemDetails message and retry successfully', () => {
    const fixture = TestBed.createComponent(ExplorePageComponent);
    fixture.detectChanges();

    const failedReq = httpMock.expectOne((r) => r.url === `${baseUrl}/api/v1/ideas`);
    failedReq.flush(
      {
        title: 'Erro de base de dados',
        detail: 'Serviço temporariamente indisponível.',
        status: 503,
      },
      { status: 503, statusText: 'Service Unavailable' }
    );
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(fixture.componentInstance.state().status).toBe('error');
    expect(el.querySelector('.state-panel--error')).toBeTruthy();
    expect(el.textContent).toContain('Serviço temporariamente indisponível.');

    const retryButton = Array.from(el.querySelectorAll('button')).find((btn) =>
      btn.textContent?.includes('Tentar novamente')
    );
    expect(retryButton).toBeTruthy();
    retryButton!.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.state().status).toBe('loading');

    const retryReq = httpMock.expectOne((r) => r.url === `${baseUrl}/api/v1/ideas`);
    retryReq.flush(pagedReadyResponse);
    fixture.detectChanges();

    expect(fixture.componentInstance.state().status).toBe('ready');
    expect(el.querySelectorAll('app-idea-card').length).toBe(2);
  });

  it('should filter by OpportunityType category chip', () => {
    const fixture = TestBed.createComponent(ExplorePageComponent);
    fixture.detectChanges();

    const initialReq = httpMock.expectOne((r) => r.url === `${baseUrl}/api/v1/ideas`);
    initialReq.flush(pagedReadyResponse);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const youtubeChip = Array.from(el.querySelectorAll<HTMLButtonElement>('.filter-chip')).find(
      (btn) => btn.textContent?.trim() === 'Nicho YouTube'
    );
    expect(youtubeChip).toBeTruthy();

    youtubeChip!.click();
    fixture.detectChanges();

    expect(youtubeChip!.getAttribute('aria-pressed')).toBe('true');

    const filteredReq = httpMock.expectOne(
      (r) =>
        r.url === `${baseUrl}/api/v1/ideas` &&
        r.params.get('opportunityType') === 'YouTubeNiche'
    );
    filteredReq.flush({
      items: [sampleIdeas[0]],
      page: 1,
      pageSize: 12,
      totalCount: 1,
      totalPages: 1,
      hasNext: false,
    });
    fixture.detectChanges();

    expect(el.querySelectorAll('app-idea-card').length).toBe(1);
    expect(el.textContent).toContain('Canal de micro-documentários');
  });

  it('should debounce search input and pass q param via switchMap', () => {
    vi.useFakeTimers();

    try {
      const fixture = TestBed.createComponent(ExplorePageComponent);
      fixture.detectChanges();

      const initialReq = httpMock.expectOne((r) => r.url === `${baseUrl}/api/v1/ideas`);
      initialReq.flush(pagedReadyResponse);
      fixture.detectChanges();

      const el = fixture.nativeElement as HTMLElement;
      const searchInput = el.querySelector('#ideas-search') as HTMLInputElement;
      searchInput.value = 'documentarios';
      searchInput.dispatchEvent(new Event('input'));
      fixture.detectChanges();

      httpMock.expectNone(
        (r) => r.url === `${baseUrl}/api/v1/ideas` && r.params.get('q') === 'documentarios'
      );

      vi.advanceTimersByTime(300);
      fixture.detectChanges();

      const searchReq = httpMock.expectOne(
        (r) => r.url === `${baseUrl}/api/v1/ideas` && r.params.get('q') === 'documentarios'
      );
      searchReq.flush({
        items: [sampleIdeas[0]],
        page: 1,
        pageSize: 12,
        totalCount: 1,
        totalPages: 1,
        hasNext: false,
      });
      fixture.detectChanges();

      expect(el.querySelectorAll('app-idea-card').length).toBe(1);
    } finally {
      vi.useRealTimers();
    }
  });

  it('should include rare ISO languages from loaded items in the language filter dropdown', () => {
    const fixture = TestBed.createComponent(ExplorePageComponent);
    fixture.detectChanges();

    const initialReq = httpMock.expectOne((r) => r.url === `${baseUrl}/api/v1/ideas`);
    initialReq.flush({
      items: [
        {
          ...sampleIdeas[0],
          originalLanguage: 'eu',
        },
      ],
      page: 1,
      pageSize: 12,
      totalCount: 1,
      totalPages: 1,
      hasNext: false,
    });
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const langSelect = el.querySelector('#filter-language') as HTMLSelectElement;
    const options = Array.from(langSelect.options).map((o) => o.value);
    expect(options).toContain('uk');
    expect(options).toContain('hi');
    expect(options).toContain('eu');
  });

  it('should support liking a card and sorting by mostLiked', () => {
    const fixture = TestBed.createComponent(ExplorePageComponent);
    fixture.detectChanges();

    const initialReq = httpMock.expectOne((r) => r.url === `${baseUrl}/api/v1/ideas`);
    initialReq.flush(pagedReadyResponse);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const firstLikeBtn = el.querySelector('app-idea-card .like-btn') as HTMLButtonElement;
    expect(firstLikeBtn.textContent).toContain('5');

    firstLikeBtn.click();
    fixture.detectChanges();
    // Optimistic increment before response
    expect(firstLikeBtn.textContent).toContain('6');
    expect(firstLikeBtn.getAttribute('aria-pressed')).toBe('true');

    const likeReq = httpMock.expectOne(
      `${baseUrl}/api/v1/ideas/${sampleIdeas[0].id}/like`
    );
    expect(likeReq.request.method).toBe('POST');
    likeReq.flush({ ideaId: sampleIdeas[0].id, likeCount: 6 });
    fixture.detectChanges();

    expect(firstLikeBtn.textContent).toContain('6');

    // Second click decrements optimistically and sends DELETE /like
    firstLikeBtn.click();
    fixture.detectChanges();
    expect(firstLikeBtn.textContent).toContain('5');
    expect(firstLikeBtn.getAttribute('aria-pressed')).toBe('false');

    const unlikeReq = httpMock.expectOne(
      `${baseUrl}/api/v1/ideas/${sampleIdeas[0].id}/like`
    );
    expect(unlikeReq.request.method).toBe('DELETE');
    unlikeReq.flush({ ideaId: sampleIdeas[0].id, likeCount: 5 });
    fixture.detectChanges();

    const sortSelect = el.querySelector('#filter-sort') as HTMLSelectElement;
    sortSelect.value = 'mostLiked';
    sortSelect.dispatchEvent(new Event('change'));
    fixture.detectChanges();

    const sortedReq = httpMock.expectOne(
      (r) =>
        r.url === `${baseUrl}/api/v1/ideas` &&
        r.params.get('sortBy') === 'mostLiked'
    );
    sortedReq.flush({
      ...pagedReadyResponse,
      items: [sampleIdeas[1], { ...sampleIdeas[0], likeCount: 5 }],
    });
    fixture.detectChanges();

    const firstCardTitle = el.querySelector('app-idea-card .idea-card__title');
    expect(firstCardTitle?.textContent).toContain('embalagens compostáveis');
  });

  it('should rollback optimistic like and keep UI intact when API fails', () => {
    const fixture = TestBed.createComponent(ExplorePageComponent);
    fixture.detectChanges();

    const initialReq = httpMock.expectOne((r) => r.url === `${baseUrl}/api/v1/ideas`);
    initialReq.flush(pagedReadyResponse);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const firstLikeBtn = el.querySelector('app-idea-card .like-btn') as HTMLButtonElement;
    firstLikeBtn.click();
    fixture.detectChanges();
    expect(firstLikeBtn.textContent).toContain('6');

    const likeReq = httpMock.expectOne(
      `${baseUrl}/api/v1/ideas/${sampleIdeas[0].id}/like`
    );
    likeReq.flush({ title: 'Error', status: 500 }, { status: 500, statusText: 'Server Error' });
    fixture.detectChanges();

    expect(firstLikeBtn.textContent).toContain('5');
    expect(firstLikeBtn.getAttribute('aria-pressed')).toBe('false');

    // Share button should be clickable without errors
    const shareBtn = el.querySelector('app-idea-card .share-btn') as HTMLButtonElement;
    expect(shareBtn).toBeTruthy();
    shareBtn.click();
  });
});
