export interface PagedResponse<T> {
  readonly items: readonly T[];
  readonly page: number;
  readonly pageSize: number;
  readonly totalCount: number;
  readonly totalPages: number;
  readonly hasNext: boolean;
}

export type OpportunityType =
  | 'Site'
  | 'YouTubeNiche'
  | 'WorkModel'
  | 'RisingField'
  | 'InternationalAdaptation';

export type SourceType = 'Human' | 'Agent';

export type CurationStatus =
  | 'PendingReview'
  | 'Curated'
  | 'Duplicate'
  | 'Rejected'
  | 'Archived';

export type IdeaSortBy = 'recent' | 'mostLiked';

export interface IdeaComment {
  readonly id: string;
  readonly ideaId: string;
  readonly authorName: string;
  readonly content: string;
  readonly languageCode: string | null;
  readonly createdAt: string;
}

export interface IdeaLikeResponse {
  readonly ideaId: string;
  readonly likeCount: number;
}

export interface CreateIdeaCommentRequest {
  readonly authorName: string | null;
  readonly content: string;
  readonly languageCode: string | null;
}

export interface IdeaSummary {
  readonly id: string;
  readonly title: string;
  readonly normalizedSummary: string;
  readonly originalLanguage: string;
  readonly workingLanguage: string;
  readonly opportunityType: OpportunityType;
  readonly niche: string;
  readonly tags: readonly string[];
  readonly originCountry: string | null;
  readonly referenceUrl: string | null;
  readonly sourceType: SourceType;
  readonly status: CurationStatus;
  readonly potentialScore: number;
  readonly likeCount: number;
  readonly commentCount: number;
  readonly createdAt: string;
}

export interface IdeaTranslation {
  readonly languageCode: string;
  readonly title: string;
  readonly summary: string;
}

export interface IdeaDetail extends IdeaSummary {
  readonly originalTitle: string | null;
  readonly originalContent: string;
  readonly sourceIdentifier: string | null;
  readonly validationScore: number;
  readonly duplicateOfIdeaId: string | null;
  readonly updatedAt: string;
  readonly translations: readonly IdeaTranslation[];
  readonly comments: readonly IdeaComment[];
}

export interface CreateIdeaSubmissionRequest {
  readonly rawContent: string;
  readonly declaredLanguage: string | null;
  readonly referenceUrl: string | null;
  readonly authorNotes: string | null;
}

export interface IdeaQueryFilters {
  readonly page?: number;
  readonly pageSize?: number;
  readonly opportunityType?: OpportunityType | '';
  readonly niche?: string;
  readonly originalLanguage?: string;
  readonly status?: CurationStatus | '';
  readonly sourceType?: SourceType | '';
  readonly q?: string;
  readonly sortBy?: IdeaSortBy;
}
