import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { API_BASE_URL } from '../config/api.config';
import {
  CreateIdeaSubmissionRequest,
  IdeaDetail,
  IdeaSummary,
  PagedResponse,
} from '../../shared/models/idea.model';
import { IdeasApiService } from './ideas-api.service';

describe('IdeasApiService', () => {
  let service: IdeasApiService;
  let httpMock: HttpTestingController;

  const baseUrl = 'http://localhost:5050';

  const sampleSummary: IdeaSummary = {
    id: '11111111-1111-1111-1111-111111111111',
    title: 'Plataforma de manutenção preditiva para frotas elétricas',
    normalizedSummary: 'Software B2B que antecipa desgaste de baterias em frotas urbanas.',
    originalLanguage: 'es',
    workingLanguage: 'pt',
    opportunityType: 'Site',
    niche: 'Mobilidade elétrica',
    tags: ['b2b', 'saas', 'frotas'],
    originCountry: 'ES',
    referenceUrl: 'https://example.com/fleet',
    sourceType: 'Human',
    status: 'Curated',
    potentialScore: 8.6,
    likeCount: 12,
    commentCount: 1,
    createdAt: '2026-12-01T10:00:00Z',
  };

  const sampleDetail: IdeaDetail = {
    ...sampleSummary,
    originalTitle: 'Plataforma de mantenimiento predictivo',
    originalContent: 'Software B2B para anticipar fallos en baterías de flotas urbanas.',
    sourceIdentifier: 'web-form',
    validationScore: 7.9,
    duplicateOfIdeaId: null,
    updatedAt: '2026-12-01T11:00:00Z',
    translations: [
      {
        languageCode: 'pt',
        title: sampleSummary.title,
        summary: sampleSummary.normalizedSummary,
      },
    ],
    comments: [
      {
        id: 'cccc3333-3333-3333-3333-333333333333',
        ideaId: sampleSummary.id,
        authorName: 'Ana',
        content: 'Ótimo mercado B2B!',
        languageCode: 'pt',
        createdAt: '2026-12-01T11:30:00Z',
      },
    ],
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: baseUrl },
      ],
    });

    service = TestBed.inject(IdeasApiService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should call GET /api/v1/ideas with defined query params only', () => {
    const mockResponse: PagedResponse<IdeaSummary> = {
      items: [sampleSummary],
      page: 2,
      pageSize: 12,
      totalCount: 15,
      totalPages: 2,
      hasNext: false,
    };

    let received: PagedResponse<IdeaSummary> | undefined;

    service
      .getIdeas({
        page: 2,
        pageSize: 12,
        opportunityType: 'Site',
        niche: 'Mobilidade',
        originalLanguage: 'es',
        status: 'Curated',
        sourceType: 'Human',
        q: '  baterias  ',
      })
      .subscribe((res) => {
        received = res;
      });

    const req = httpMock.expectOne((request) => request.url === `${baseUrl}/api/v1/ideas`);
    expect(req.request.method).toBe('GET');
    expect(req.request.params.get('page')).toBe('2');
    expect(req.request.params.get('pageSize')).toBe('12');
    expect(req.request.params.get('opportunityType')).toBe('Site');
    expect(req.request.params.get('niche')).toBe('Mobilidade');
    expect(req.request.params.get('originalLanguage')).toBe('es');
    expect(req.request.params.get('status')).toBe('Curated');
    expect(req.request.params.get('sourceType')).toBe('Human');
    expect(req.request.params.get('q')).toBe('baterias');

    req.flush(mockResponse);
    expect(received).toEqual(mockResponse);
  });

  it('should omit empty filter query params in getIdeas', () => {
    service
      .getIdeas({
        page: 1,
        opportunityType: '',
        originalLanguage: '',
        status: '',
        q: '   ',
      })
      .subscribe();

    const req = httpMock.expectOne((request) => request.url === `${baseUrl}/api/v1/ideas`);
    expect(req.request.params.keys()).toEqual(['page']);
    req.flush({
      items: [],
      page: 1,
      pageSize: 20,
      totalCount: 0,
      totalPages: 0,
      hasNext: false,
    });
  });

  it('should call GET /api/v1/ideas/{id} in getIdeaById', () => {
    let received: IdeaDetail | undefined;

    service.getIdeaById(sampleDetail.id).subscribe((res) => {
      received = res;
    });

    const req = httpMock.expectOne(`${baseUrl}/api/v1/ideas/${sampleDetail.id}`);
    expect(req.request.method).toBe('GET');

    req.flush(sampleDetail);
    expect(received).toEqual(sampleDetail);
  });

  it('should POST CreateIdeaSubmissionRequest to /api/v1/ideas/submissions in submitIdea', () => {
    const payload: CreateIdeaSubmissionRequest = {
      rawContent: 'Plataforma de alquiler de herramientas entre vecinos en barrios urbanos.',
      declaredLanguage: 'es',
      referenceUrl: 'https://example.com/tools',
      authorNotes: 'Modelo popular em Madrid',
    };

    let received: IdeaDetail | undefined;

    service.submitIdea(payload).subscribe((res) => {
      received = res;
    });

    const req = httpMock.expectOne(`${baseUrl}/api/v1/ideas/submissions`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(payload);

    req.flush(sampleDetail, { status: 201, statusText: 'Created' });
    expect(received).toEqual(sampleDetail);
  });

  it('should POST like and comment endpoints', () => {
    let likeCount = 0;
    service.likeIdea(sampleSummary.id).subscribe((res) => {
      likeCount = res.likeCount;
    });

    const likeReq = httpMock.expectOne(`${baseUrl}/api/v1/ideas/${sampleSummary.id}/like`);
    expect(likeReq.request.method).toBe('POST');
    likeReq.flush({ ideaId: sampleSummary.id, likeCount: 13 });
    expect(likeCount).toBe(13);

    let createdAuthor = '';
    service
      .addComment(sampleSummary.id, {
        authorName: 'Carlos',
        content: 'Muito útil para logística urbana!',
        languageCode: 'pt',
      })
      .subscribe((res) => {
        createdAuthor = res.authorName;
      });

    const commentReq = httpMock.expectOne(`${baseUrl}/api/v1/ideas/${sampleSummary.id}/comments`);
    expect(commentReq.request.method).toBe('POST');
    commentReq.flush(
      {
        id: 'dddd4444-4444-4444-4444-444444444444',
        ideaId: sampleSummary.id,
        authorName: 'Carlos',
        content: 'Muito útil para logística urbana!',
        languageCode: 'pt',
        createdAt: '2026-12-01T12:00:00Z',
      },
      { status: 201, statusText: 'Created' }
    );
    expect(createdAuthor).toBe('Carlos');

    let unlikeCount = 0;
    service.unlikeIdea(sampleSummary.id).subscribe((res) => {
      unlikeCount = res.likeCount;
    });

    const unlikeReq = httpMock.expectOne(`${baseUrl}/api/v1/ideas/${sampleSummary.id}/like`);
    expect(unlikeReq.request.method).toBe('DELETE');
    unlikeReq.flush({ ideaId: sampleSummary.id, likeCount: 12 });
    expect(unlikeCount).toBe(12);
  });
});
