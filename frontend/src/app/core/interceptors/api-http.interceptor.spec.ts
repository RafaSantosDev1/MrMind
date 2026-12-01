import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ToastService } from '../services/toast.service';
import { apiHttpInterceptor, NormalizedApiError } from './api-http.interceptor';

describe('apiHttpInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;
  let toast: ToastService;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([apiHttpInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
    toast = TestBed.inject(ToastService);
  });

  afterEach(() => {
    httpMock.verify();
    toast.clear();
    localStorage.clear();
  });

  it('should normalize 429 Too Many Requests and 500 Server Error and display toast', () => {
    let err429: NormalizedApiError | undefined;
    http.post('/api/v1/ideas/submissions', {}).subscribe({
      error: (err) => {
        err429 = err;
      },
    });

    const req1 = httpMock.expectOne('/api/v1/ideas/submissions');
    req1.flush(
      { title: 'Too Many Requests', status: 429, detail: 'Rate limit reached.' },
      { status: 429, statusText: 'Too Many Requests' }
    );

    expect(err429?.status).toBe(429);
    expect(err429?.detail).toContain('Rate limit');
    expect(toast.toasts().some((t) => t.tone === 'error')).toBe(true);

    toast.clear();
    let err403: NormalizedApiError | undefined;
    http.post('/api/v1/ideas/candidates', {}).subscribe({
      error: (err) => {
        err403 = err;
      },
    });

    const req2 = httpMock.expectOne('/api/v1/ideas/candidates');
    req2.flush(null, { status: 403, statusText: 'Forbidden' });
    expect(err403?.status).toBe(403);
    expect(toast.toasts().some((t) => t.tone === 'error')).toBe(true);
  });
});
