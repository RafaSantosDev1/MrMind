import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { IdeasApiService } from '../services/ideas-api.service';
import { API_BASE_URL } from '../config/api.config';
import { apiHttpInterceptor } from '../interceptors/api-http.interceptor';
import { I18nService } from './i18n.service';
import { UiLocale } from './i18n.types';

describe('I18nService', () => {
  let service: I18nService;
  let api: IdeasApiService;
  let httpMock: HttpTestingController;
  const baseUrl = 'http://localhost:5050';

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([apiHttpInterceptor])),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: baseUrl },
      ],
    });
    service = TestBed.inject(I18nService);
    api = TestBed.inject(IdeasApiService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('should default to Portuguese (pt) and translate across all 6 supported locales', () => {
    expect(service.locale()).toBe('pt');
    expect(service.t('explore.title')).toBe('Arquivo Curatorial de Ideias');

    const cases: readonly [UiLocale, string][] = [
      ['en', 'Curatorial Idea Archive'],
      ['es', 'Archivo Curatorial de Ideas'],
      ['fr', 'Archive Curatoriale d’Idées'],
      ['zh', '跨语言创意策展档案'],
      ['ja', '多言語アイデア・アーカイブ'],
      ['pt', 'Arquivo Curatorial de Ideias'],
    ];

    for (const [locale, expectedTitle] of cases) {
      service.setLocale(locale);
      expect(service.locale()).toBe(locale);
      expect(service.t('explore.title')).toBe(expectedTitle);
      expect(document.documentElement.lang).toBe(locale);
      expect(localStorage.getItem('mrmind.ui.locale')).toBe(locale);
    }
  });

  it('should interpolate parameters and send Accept-Language header matching active locale', () => {
    service.setLocale('ja');
    expect(service.t('explore.pageInfo', { page: 2, total: 5 })).toBe('2 / 5 ページ');

    api.getIdeas({ page: 1 }).subscribe();
    const req = httpMock.expectOne((r) => r.url === `${baseUrl}/api/v1/ideas`);
    expect(req.request.headers.get('Accept-Language')).toBe('ja');
    req.flush({
      items: [],
      page: 1,
      pageSize: 20,
      totalCount: 0,
      totalPages: 0,
      hasNext: false,
    });
  });
});
