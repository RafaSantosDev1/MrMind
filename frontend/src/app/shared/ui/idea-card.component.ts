import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { IdeasApiService } from '../../core/services/ideas-api.service';
import { LikesStoreService } from '../../core/services/likes-store.service';
import { ToastService } from '../../core/services/toast.service';
import { IdeaLikeResponse, IdeaSummary, OpportunityType } from '../models/idea.model';
import {
  formatLanguagePair,
  getLanguageLabel,
  getOriginDisplay,
  getTrendDisplay,
} from '../models/idea-display.utils';
import { IconComponent } from './icon/icon.component';
import { IconName } from './icon/icon-registry';

@Component({
  selector: 'app-idea-card',
  imports: [RouterLink, TranslatePipe, IconComponent],
  templateUrl: './idea-card.component.html',
  styleUrl: './idea-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class IdeaCardComponent {
  private readonly ideasApi = inject(IdeasApiService);
  private readonly likesStore = inject(LikesStoreService);
  private readonly toastService = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly i18n = inject(I18nService);

  readonly idea = input.required<IdeaSummary>();
  readonly liked = output<IdeaLikeResponse>();

  readonly liking = signal(false);

  readonly hasLiked = computed(() => this.likesStore.isLiked(this.idea().id));

  protected readonly categoryLabel = computed(() =>
    this.i18n.t(`categories.${this.idea().opportunityType}`)
  );

  protected readonly categoryIcon = computed<IconName>(() =>
    iconForCategory(this.idea().opportunityType)
  );

  protected readonly statusLabel = computed(() =>
    this.i18n.t(`statuses.${this.idea().status}`)
  );

  protected readonly origin = computed(() => {
    const info = getOriginDisplay(this.idea().sourceType);
    return {
      dataOrigin: info.dataOrigin,
      icon: (info.dataOrigin === 'Radar' ? 'sparkles' : 'user') as IconName,
      label: this.i18n.t(info.labelKey),
    };
  });

  protected readonly languagePair = computed(() =>
    formatLanguagePair(this.idea().originalLanguage, this.idea().workingLanguage)
  );

  protected readonly originalLanguageLabel = computed(() =>
    getLanguageLabel(this.idea().originalLanguage, this.i18n.locale())
  );

  protected readonly trend = computed(() => getTrendDisplay(this.idea().potentialScore));

  protected readonly visibleTags = computed(() => this.idea().tags.slice(0, 3));

  protected readonly overflowTagsCount = computed(() =>
    Math.max(0, this.idea().tags.length - 3)
  );

  onToggleLike(): void {
    if (this.liking()) {
      return;
    }

    const currentIdea = this.idea();
    const currentlyLiked = this.hasLiked();
    const optimisticLiked = !currentlyLiked;
    const previousCount = currentIdea.likeCount;
    const optimisticCount = optimisticLiked
      ? previousCount + 1
      : Math.max(0, previousCount - 1);

    this.liking.set(true);
    this.likesStore.setLiked(currentIdea.id, optimisticLiked);
    this.liked.emit({ ideaId: currentIdea.id, likeCount: optimisticCount });

    const request$ = optimisticLiked
      ? this.ideasApi.likeIdea(currentIdea.id)
      : this.ideasApi.unlikeIdea(currentIdea.id);

    request$
      .pipe(
        finalize(() => this.liking.set(false)),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe({
        next: (response) => {
          this.liked.emit(response);
        },
        error: () => {
          this.likesStore.setLiked(currentIdea.id, currentlyLiked);
          this.liked.emit({ ideaId: currentIdea.id, likeCount: previousCount });
          this.toastService.error(this.i18n.t('toasts.likeError'));
        },
      });
  }

  async onShare(): Promise<void> {
    const currentIdea = this.idea();
    const shareUrl =
      typeof window !== 'undefined'
        ? `${window.location.origin}/ideas/${currentIdea.id}`
        : `/ideas/${currentIdea.id}`;

    if (typeof navigator !== 'undefined' && typeof navigator.share === 'function') {
      try {
        await navigator.share({ title: currentIdea.title, url: shareUrl });
        return;
      } catch {
        // Fall through to clipboard copy if share was cancelled or unsupported.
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
