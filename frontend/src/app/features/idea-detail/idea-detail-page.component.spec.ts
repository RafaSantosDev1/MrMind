import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { convertToParamMap, ActivatedRoute, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { API_BASE_URL } from '../../core/config/api.config';
import { apiHttpInterceptor } from '../../core/interceptors/api-http.interceptor';
import { IdeaDetail } from '../../shared/models/idea.model';
import { IdeaDetailPageComponent } from './idea-detail-page.component';

describe('IdeaDetailPageComponent', () => {
  let httpMock: HttpTestingController;
  const baseUrl = 'http://localhost:5050';
  const ideaId = '11111111-1111-1111-1111-111111111111';

  const sampleDetail: IdeaDetail = {
    id: ideaId,
    title: 'Plataforma de habitação devoluta rural',
    normalizedSummary: 'Modelo japonês adaptado à Península Ibérica.',
    originalLanguage: 'ja',
    workingLanguage: 'pt',
    opportunityType: 'InternationalAdaptation',
    niche: 'remote-work',
    tags: ['rural', 'imobiliario'],
    originCountry: 'JP',
    referenceUrl: null,
    sourceType: 'Human',
    status: 'Curated',
    potentialScore: 8.4,
    likeCount: 10,
    commentCount: 1,
    createdAt: '2026-12-01T10:00:00Z',
    originalTitle: '空き家マッチング',
    originalContent: '日本の地方自治体向けの空き家マッチングプラットフォーム。',
    sourceIdentifier: 'human-web',
    validationScore: 7.1,
    duplicateOfIdeaId: null,
    updatedAt: '2026-12-01T10:00:00Z',
    translations: [],
    comments: [
      {
        id: 'c1',
        ideaId,
        authorName: 'Marta',
        content: 'Ideia fantástica!',
        languageCode: 'pt',
        createdAt: '2026-12-01T11:00:00Z',
      },
    ],
  };

  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [IdeaDetailPageComponent],
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([apiHttpInterceptor])),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: baseUrl },
        {
          provide: ActivatedRoute,
          useValue: { paramMap: of(convertToParamMap({ id: ideaId })) },
        },
      ],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('should render existing likes and comments, increment likes, and post new comments', () => {
    const fixture = TestBed.createComponent(IdeaDetailPageComponent);
    fixture.detectChanges();

    const detailReq = httpMock.expectOne(`${baseUrl}/api/v1/ideas/${ideaId}`);
    detailReq.flush(sampleDetail);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('10 likes');
    expect(el.textContent).toContain('Comentários (1)');
    expect(el.textContent).toContain('Ideia fantástica!');

    const likeBtn = el.querySelector('.like-btn') as HTMLButtonElement;
    likeBtn.click();
    const likeReq = httpMock.expectOne(`${baseUrl}/api/v1/ideas/${ideaId}/like`);
    expect(likeReq.request.method).toBe('POST');
    likeReq.flush({ ideaId, likeCount: 11 });
    fixture.detectChanges();

    expect(el.textContent).toContain('11 likes');

    fixture.componentInstance.commentForm.setValue({
      authorName: 'João',
      content: 'Seria ótimo integrar mapas de fibra ótica rural.',
      languageCode: 'pt',
    });
    fixture.componentInstance.onCommentSubmit();
    fixture.detectChanges();

    const commentReq = httpMock.expectOne(`${baseUrl}/api/v1/ideas/${ideaId}/comments`);
    expect(commentReq.request.method).toBe('POST');
    commentReq.flush(
      {
        id: 'c2',
        ideaId,
        authorName: 'João',
        content: 'Seria ótimo integrar mapas de fibra ótica rural.',
        languageCode: 'pt',
        createdAt: '2026-12-01T12:00:00Z',
      },
      { status: 201, statusText: 'Created' }
    );
    fixture.detectChanges();

    expect(el.textContent).toContain('Comentários (2)');
    expect(el.textContent).toContain('João');
    expect(el.textContent).toContain('Seria ótimo integrar mapas de fibra ótica rural.');

    // Toggle like off (DELETE /like) and trigger Share button
    likeBtn.click();
    fixture.detectChanges();
    expect(el.textContent).toContain('10 likes');
    const unlikeReq = httpMock.expectOne(`${baseUrl}/api/v1/ideas/${ideaId}/like`);
    expect(unlikeReq.request.method).toBe('DELETE');
    unlikeReq.flush({ ideaId, likeCount: 10 });
    fixture.detectChanges();

    const shareBtn = el.querySelector('.share-btn') as HTMLButtonElement;
    expect(shareBtn).toBeTruthy();
    shareBtn.click();
  });
});
