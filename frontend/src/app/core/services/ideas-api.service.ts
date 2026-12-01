import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../config/api.config';
import {
  CreateIdeaCommentRequest,
  CreateIdeaSubmissionRequest,
  IdeaComment,
  IdeaDetail,
  IdeaLikeResponse,
  IdeaQueryFilters,
  IdeaSummary,
  PagedResponse,
} from '../../shared/models/idea.model';

@Injectable({
  providedIn: 'root',
})
export class IdeasApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  private get ideasEndpoint(): string {
    return `${this.baseUrl}/api/v1/ideas`;
  }

  getIdeas(filters: IdeaQueryFilters = {}): Observable<PagedResponse<IdeaSummary>> {
    let params = new HttpParams();

    if (filters.page !== undefined) {
      params = params.set('page', String(filters.page));
    }
    if (filters.pageSize !== undefined) {
      params = params.set('pageSize', String(filters.pageSize));
    }
    if (filters.opportunityType) {
      params = params.set('opportunityType', filters.opportunityType);
    }
    if (filters.niche?.trim()) {
      params = params.set('niche', filters.niche.trim());
    }
    if (filters.originalLanguage?.trim()) {
      params = params.set('originalLanguage', filters.originalLanguage.trim());
    }
    if (filters.status) {
      params = params.set('status', filters.status);
    }
    if (filters.sourceType) {
      params = params.set('sourceType', filters.sourceType);
    }
    if (filters.q?.trim()) {
      params = params.set('q', filters.q.trim());
    }
    if (filters.sortBy) {
      params = params.set('sortBy', filters.sortBy);
    }

    return this.http.get<PagedResponse<IdeaSummary>>(this.ideasEndpoint, { params });
  }

  getIdeaById(id: string): Observable<IdeaDetail> {
    return this.http.get<IdeaDetail>(`${this.ideasEndpoint}/${encodeURIComponent(id)}`);
  }

  submitIdea(payload: CreateIdeaSubmissionRequest): Observable<IdeaDetail> {
    return this.http.post<IdeaDetail>(`${this.ideasEndpoint}/submissions`, payload);
  }

  likeIdea(id: string): Observable<IdeaLikeResponse> {
    return this.http.post<IdeaLikeResponse>(
      `${this.ideasEndpoint}/${encodeURIComponent(id)}/like`,
      {}
    );
  }

  unlikeIdea(id: string): Observable<IdeaLikeResponse> {
    return this.http.delete<IdeaLikeResponse>(
      `${this.ideasEndpoint}/${encodeURIComponent(id)}/like`
    );
  }

  addComment(id: string, payload: CreateIdeaCommentRequest): Observable<IdeaComment> {
    return this.http.post<IdeaComment>(
      `${this.ideasEndpoint}/${encodeURIComponent(id)}/comments`,
      payload
    );
  }
}
