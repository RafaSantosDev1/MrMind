import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators,
} from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import {
  BehaviorSubject,
  catchError,
  combineLatest,
  EMPTY,
  finalize,
  map,
  switchMap,
  tap,
} from 'rxjs';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { extractApiErrorMessage } from '../../core/interceptors/api-http.interceptor';
import { IdeasApiService } from '../../core/services/ideas-api.service';
import { LikesStoreService } from '../../core/services/likes-store.service';
import { ToastService } from '../../core/services/toast.service';
import {
  formatLanguagePair,
  getLanguageLabel,
  getLanguageOptions,
  getOriginDisplay,
  getTrendDisplay,
} from '../../shared/models/idea-display.utils';
import { CreateIdeaCommentRequest, IdeaDetail, OpportunityType } from '../../shared/models/idea.model';
import { IconComponent } from '../../shared/ui/icon/icon.component';
import { IconName } from '../../shared/ui/icon/icon-registry';

export interface IdeaDetailState {
  readonly status: 'loading' | 'ready' | 'error';
  readonly idea: IdeaDetail | null;
  readonly errorMessage: string | null;
}

function trimmedMinLengthValidator(minLength: number): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const raw = typeof control.value === 'string' ? control.value.trim() : '';
    if (raw.length === 0) {
      return { required: true };
    }
    if (raw.length < minLength) {
      return { minlength: { requiredLength: minLength, actualLength: raw.length } };
    }
    return null;
  };
}

@Component({
  selector: 'app-idea-detail-page',
  imports: [RouterLink, DatePipe, ReactiveFormsModule, TranslatePipe, IconComponent],
  templateUrl: './idea-detail-page.component.html',
  styleUrl: './idea-detail-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class IdeaDetailPageComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly ideasApi = inject(IdeasApiService);
  private readonly likesStore = inject(LikesStoreService);
  private readonly toastService = inject(ToastService);
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  private readonly reload$ = new BehaviorSubject<number>(0);
  protected readonly i18n = inject(I18nService);

  protected readonly languageOptions = computed(() => getLanguageOptions(this.i18n.locale()));

  readonly state = signal<IdeaDetailState>({
    status: 'loading',
    idea: null,
    errorMessage: null,
  });

  readonly showOriginalExpanded = signal(true);
  readonly liking = signal(false);

  readonly hasLiked = computed(() => {
    const idea = this.state().idea;
    return idea ? this.likesStore.isLiked(idea.id) : false;
  });

  readonly commentForm = this.fb.group({
    authorName: this.fb.control('', [Validators.maxLength(80)]),
    content: this.fb.control('', [trimmedMinLengthValidator(2), Validators.maxLength(2000)]),
    languageCode: this.fb.control(''),
  });

  readonly commentSubmitted = signal(false);
  readonly postingComment = signal(false);
  readonly commentError = signal<string | null>(null);

  readonly categoryLabel = computed(() => {
    const idea = this.state().idea;
    return idea ? this.i18n.t(`categories.${idea.opportunityType}`) : '';
  });

  readonly categoryIcon = computed<IconName>(() => {
    const type = this.state().idea?.opportunityType;
    return type ? iconForCategory(type) : 'monitor';
  });

  readonly statusLabel = computed(() => {
    const idea = this.state().idea;
    return idea ? this.i18n.t(`statuses.${idea.status}`) : '';
  });

  readonly origin = computed(() => {
    const idea = this.state().idea;
    if (!idea) {
      return { dataOrigin: 'Human' as const, icon: 'user' as IconName, label: '' };
    }
    const info = getOriginDisplay(idea.sourceType);
    return {
      dataOrigin: info.dataOrigin,
      icon: (info.dataOrigin === 'Radar' ? 'sparkles' : 'user') as IconName,
      label: this.i18n.t(info.labelKey),
    };
  });

  readonly languagePair = computed(() => {
    const idea = this.state().idea;
    return idea ? formatLanguagePair(idea.originalLanguage, idea.workingLanguage) : '';
  });

  readonly originalLanguageLabel = computed(() => {
    const idea = this.state().idea;
    return idea ? getLanguageLabel(idea.originalLanguage, this.i18n.locale()) : '';
  });

  readonly workingLanguageLabel = computed(() => {
    const idea = this.state().idea;
    return idea ? getLanguageLabel(idea.workingLanguage, this.i18n.locale()) : '';
  });

  readonly potentialTrend = computed(() => {
    const idea = this.state().idea;
    return getTrendDisplay(idea?.potentialScore ?? 0);
  });

  readonly validationTrend = computed(() => {
    const idea = this.state().idea;
    return getTrendDisplay(idea?.validationScore ?? 0);
  });

  readonly safeReferenceUrl = computed(() => {
    const url = this.state().idea?.referenceUrl?.trim();
    if (!url) {
      return null;
    }
    try {
      const parsed = new URL(url);
      return parsed.protocol === 'http:' || parsed.protocol === 'https:' ? parsed.href : null;
    } catch {
      return null;
    }
  });

  constructor() {
    const id$ = this.route.paramMap.pipe(map((params) => params.get('id') ?? ''));

    combineLatest([id$, this.reload$])
      .pipe(
        tap(() => {
          this.state.set({
            status: 'loading',
            idea: null,
            errorMessage: null,
          });
        }),
        switchMap(([id]) => {
          if (!id) {
            this.state.set({
              status: 'error',
              idea: null,
              errorMessage: this.i18n.t('detail.invalidId'),
            });
            return EMPTY;
          }

          return this.ideasApi.getIdeaById(id).pipe(
            catchError((err: unknown) => {
              this.state.set({
                status: 'error',
                idea: null,
                errorMessage: extractApiErrorMessage(err, this.i18n.t('detail.errorFallback')),
              });
              return EMPTY;
            })
          );
        }),
        takeUntilDestroyed()
      )
      .subscribe((idea) => {
        this.state.set({
          status: 'ready',
          idea,
          errorMessage: null,
        });
      });
  }

  retry(): void {
    this.reload$.next(this.reload$.value + 1);
  }

  toggleOriginal(open: boolean): void {
    this.showOriginalExpanded.set(open);
  }

  onLike(): void {
    const idea = this.state().idea;
    if (!idea || this.liking()) {
      return;
    }

    const currentlyLiked = this.hasLiked();
    const optimisticLiked = !currentlyLiked;
    const previousCount = idea.likeCount;
    const optimisticCount = optimisticLiked
      ? previousCount + 1
      : Math.max(0, previousCount - 1);

    this.liking.set(true);
    this.likesStore.setLiked(idea.id, optimisticLiked);
    this.updateIdeaLikeCount(optimisticCount);

    const request$ = optimisticLiked
      ? this.ideasApi.likeIdea(idea.id)
      : this.ideasApi.unlikeIdea(idea.id);

    request$
      .pipe(
        finalize(() => this.liking.set(false)),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe({
        next: (response) => {
          this.updateIdeaLikeCount(response.likeCount);
        },
        error: () => {
          this.likesStore.setLiked(idea.id, currentlyLiked);
          this.updateIdeaLikeCount(previousCount);
          this.toastService.error(this.i18n.t('toasts.likeError'));
        },
      });
  }

  async onShare(): Promise<void> {
    const idea = this.state().idea;
    if (!idea) {
      return;
    }

    const shareUrl =
      typeof window !== 'undefined'
        ? `${window.location.origin}/ideas/${idea.id}`
        : `/ideas/${idea.id}`;

    if (typeof navigator !== 'undefined' && typeof navigator.share === 'function') {
      try {
        await navigator.share({ title: idea.title, url: shareUrl });
        return;
      } catch {
        // Fall through to clipboard copy.
      }
    }

    if (typeof navigator !== 'undefined' && navigator.clipboard?.writeText) {
      try {
        await navigator.clipboard.writeText(shareUrl);
        this.toastService.success(this.i18n.t('toasts.shareCopied'));
        return;
      } catch {
        // Fall through to fallback toast.
      }
    }

    this.toastService.info(this.i18n.t('toasts.shareFallback'));
  }

  isCommentContentInvalid(): boolean {
    const control = this.commentForm.controls.content;
    return control.invalid && (control.touched || this.commentSubmitted());
  }

  onCommentSubmit(): void {
    const idea = this.state().idea;
    if (!idea) {
      return;
    }

    this.commentSubmitted.set(true);
    this.commentError.set(null);

    if (this.commentForm.invalid) {
      this.commentForm.markAllAsTouched();
      return;
    }

    if (this.postingComment()) {
      return;
    }

    const raw = this.commentForm.getRawValue();
    const payload: CreateIdeaCommentRequest = {
      authorName: raw.authorName.trim() || null,
      content: raw.content.trim(),
      languageCode: raw.languageCode.trim() || null,
    };

    this.postingComment.set(true);
    this.ideasApi
      .addComment(idea.id, payload)
      .pipe(
        finalize(() => this.postingComment.set(false)),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe({
        next: (createdComment) => {
          this.commentSubmitted.set(false);
          this.commentForm.reset({
            authorName: raw.authorName.trim(),
            content: '',
            languageCode: raw.languageCode,
          });
          this.state.update((prev) => {
            if (!prev.idea) {
              return prev;
            }
            const nextComments = [createdComment, ...prev.idea.comments];
            return {
              ...prev,
              idea: {
                ...prev.idea,
                commentCount: nextComments.length,
                comments: nextComments,
              },
            };
          });
        },
        error: (err: unknown) => {
          this.commentError.set(
            extractApiErrorMessage(err, this.i18n.t('detail.commentErrorFallback'))
          );
        },
      });
  }

  protected formatCommentLanguage(code: string): string {
    return getLanguageLabel(code, this.i18n.locale());
  }

  private updateIdeaLikeCount(likeCount: number): void {
    this.state.update((prev) =>
      prev.idea
        ? {
            ...prev,
            idea: {
              ...prev.idea,
              likeCount,
            },
          }
        : prev
    );
  }
}

function iconForCategory(type: OpportunityType): IconName {
  switch (type) {
    case 'Site':
      return 'monitor';
    case 'YouTubeNiche':
      return 'video';
    case 'WorkModel':
      return 'briefcase';
    case 'RisingField':
      return 'trending-up';
    case 'InternationalAdaptation':
      return 'globe';
  }
}
