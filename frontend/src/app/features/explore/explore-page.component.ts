import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import {
  BehaviorSubject,
  catchError,
  combineLatest,
  debounceTime,
  distinctUntilChanged,
  EMPTY,
  map,
  merge,
  startWith,
  Subject,
  switchMap,
  tap,
} from 'rxjs';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { extractApiErrorMessage } from '../../core/interceptors/api-http.interceptor';
import { IdeasApiService } from '../../core/services/ideas-api.service';
import {
  CURATION_STATUS_VALUES,
  getLanguageLabel,
  getLanguageOptions,
  OPPORTUNITY_TYPE_VALUES,
  SelectOption,
} from '../../shared/models/idea-display.utils';
import {
  CurationStatus,
  IdeaLikeResponse,
  IdeaSortBy,
  IdeaSummary,
  OpportunityType,
} from '../../shared/models/idea.model';
import { IdeaCardComponent } from '../../shared/ui/idea-card.component';
import { IconComponent } from '../../shared/ui/icon/icon.component';

export type ExploreViewStatus = 'loading' | 'ready' | 'empty' | 'error';

export interface ExploreState {
  readonly status: ExploreViewStatus;
  readonly items: readonly IdeaSummary[];
  readonly page: number;
  readonly pageSize: number;
  readonly totalCount: number;
  readonly totalPages: number;
  readonly hasNext: boolean;
  readonly errorMessage: string | null;
}

interface FilterSnapshot {
  readonly opportunityType: OpportunityType | '';
  readonly originalLanguage: string;
  readonly status: CurationStatus | '';
  readonly sortBy: IdeaSortBy;
  readonly page: number;
  readonly pageSize: number;
  readonly tick: number;
}

const DEFAULT_PAGE_SIZE = 12;

@Component({
  selector: 'app-explore-page',
  imports: [RouterLink, IdeaCardComponent, TranslatePipe, IconComponent],
  templateUrl: './explore-page.component.html',
  styleUrl: './explore-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ExplorePageComponent {
  private readonly ideasApi = inject(IdeasApiService);
  protected readonly i18n = inject(I18nService);

  protected readonly skeletonPlaceholders = [0, 1, 2, 3, 4, 5] as const;

  readonly opportunityOptions = computed<readonly SelectOption<OpportunityType>[]>(() =>
    OPPORTUNITY_TYPE_VALUES.map((value) => ({
      value,
      label: this.i18n.t(`categories.${value}`),
    }))
  );

  readonly statusOptions = computed<readonly SelectOption<CurationStatus>[]>(() =>
    CURATION_STATUS_VALUES.map((value) => ({
      value,
      label: this.i18n.t(`statuses.${value}`),
    }))
  );

  readonly searchInput = signal<string>('');
  readonly selectedCategory = signal<OpportunityType | ''>('');
  readonly selectedLanguage = signal<string>('');
  readonly selectedStatus = signal<CurationStatus | ''>('');
  readonly selectedSort = signal<IdeaSortBy>('recent');
  readonly currentPage = signal<number>(1);
  private reloadTick = 0;

  readonly state = signal<ExploreState>({
    status: 'loading',
    items: [],
    page: 1,
    pageSize: DEFAULT_PAGE_SIZE,
    totalCount: 0,
    totalPages: 0,
    hasNext: false,
    errorMessage: null,
  });

  readonly hasActiveFilters = computed(
    () =>
      this.searchInput().trim().length > 0 ||
      this.selectedCategory() !== '' ||
      this.selectedLanguage() !== '' ||
      this.selectedStatus() !== ''
  );

  readonly availableLanguageOptions = computed<readonly SelectOption[]>(() => {
    const uiLocale = this.i18n.locale();
    const base = getLanguageOptions(uiLocale);
    const known = new Set(base.map((opt) => opt.value.toLowerCase()));
    const extra: SelectOption[] = [];

    for (const item of this.state().items) {
      const code = item.originalLanguage.trim().toLowerCase();
      if (code && !known.has(code)) {
        known.add(code);
        extra.push({ value: code, label: getLanguageLabel(code, uiLocale) });
      }
    }

    const selected = this.selectedLanguage().trim().toLowerCase();
    if (selected && !known.has(selected)) {
      extra.push({ value: selected, label: getLanguageLabel(selected, uiLocale) });
    }

    return extra.length > 0 ? [...base, ...extra] : base;
  });

  private readonly searchInput$ = new Subject<string>();
  private readonly immediateSearch$ = new Subject<string>();
  private readonly filters$ = new BehaviorSubject<FilterSnapshot>(this.buildFilterSnapshot());

  constructor() {
    const debouncedSearch$ = merge(
      this.searchInput$.pipe(
        map((value) => value.trim()),
        debounceTime(300)
      ),
      this.immediateSearch$.pipe(map((value) => value.trim()))
    ).pipe(
      startWith(''),
      distinctUntilChanged(),
      tap(() => {
        if (this.currentPage() !== 1) {
          this.currentPage.set(1);
          this.filters$.next(this.buildFilterSnapshot());
        }
      })
    );

    combineLatest([debouncedSearch$, this.filters$])
      .pipe(
        tap(() => {
          this.state.update((prev) => ({
            ...prev,
            status: 'loading',
            errorMessage: null,
          }));
        }),
        switchMap(([q, filters]) =>
          this.ideasApi
            .getIdeas({
              page: filters.page,
              pageSize: filters.pageSize,
              opportunityType: filters.opportunityType,
              originalLanguage: filters.originalLanguage,
              status: filters.status,
              sortBy: filters.sortBy,
              q,
            })
            .pipe(
              catchError((err: unknown) => {
                this.state.update((prev) => ({
                  ...prev,
                  status: 'error',
                  items: [],
                  errorMessage: extractApiErrorMessage(err, this.i18n.t('explore.errorFallback')),
                }));
                return EMPTY;
              })
            )
        ),
        takeUntilDestroyed()
      )
      .subscribe((response) => {
        this.state.set({
          status: response.items.length === 0 ? 'empty' : 'ready',
          items: response.items,
          page: response.page,
          pageSize: response.pageSize,
          totalCount: response.totalCount,
          totalPages: response.totalPages,
          hasNext: response.hasNext,
          errorMessage: null,
        });
      });
  }

  onSearchChange(value: string): void {
    this.searchInput.set(value);
    this.searchInput$.next(value);
  }

  selectCategory(category: OpportunityType | ''): void {
    if (this.selectedCategory() === category) {
      return;
    }
    this.selectedCategory.set(category);
    this.currentPage.set(1);
    this.emitFilters();
  }

  onLanguageChange(language: string): void {
    this.selectedLanguage.set(language);
    this.currentPage.set(1);
    this.emitFilters();
  }

  onStatusChange(status: string): void {
    this.selectedStatus.set(status as CurationStatus | '');
    this.currentPage.set(1);
    this.emitFilters();
  }

  onSortChange(sortBy: string): void {
    const normalized: IdeaSortBy = sortBy === 'mostLiked' ? 'mostLiked' : 'recent';
    if (this.selectedSort() === normalized) {
      return;
    }
    this.selectedSort.set(normalized);
    this.currentPage.set(1);
    this.emitFilters();
  }

  onIdeaLiked(event: IdeaLikeResponse): void {
    this.state.update((prev) => {
      const updated = prev.items.map((item) =>
        item.id === event.ideaId ? { ...item, likeCount: event.likeCount } : item
      );

      const ordered =
        this.selectedSort() === 'mostLiked'
          ? [...updated].sort((a, b) => b.likeCount - a.likeCount)
          : updated;

      return {
        ...prev,
        items: ordered,
      };
    });
  }

  goToPage(page: number): void {
    if (page < 1 || page === this.currentPage()) {
      return;
    }
    this.currentPage.set(page);
    this.emitFilters();
  }

  retry(): void {
    this.reloadTick += 1;
    this.emitFilters();
  }

  clearFilters(): void {
    this.searchInput.set('');
    this.selectedCategory.set('');
    this.selectedLanguage.set('');
    this.selectedStatus.set('');
    this.currentPage.set(1);
    this.immediateSearch$.next('');
    this.emitFilters();
  }

  private emitFilters(): void {
    this.filters$.next(this.buildFilterSnapshot());
  }

  private buildFilterSnapshot(): FilterSnapshot {
    return {
      opportunityType: this.selectedCategory(),
      originalLanguage: this.selectedLanguage(),
      status: this.selectedStatus(),
      sortBy: this.selectedSort(),
      page: this.currentPage(),
      pageSize: DEFAULT_PAGE_SIZE,
      tick: this.reloadTick,
    };
  }
}
