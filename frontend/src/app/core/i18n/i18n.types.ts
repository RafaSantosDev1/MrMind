export type UiLocale = 'pt' | 'en' | 'es' | 'fr' | 'zh' | 'ja';

export interface UiLocaleOption {
  readonly code: UiLocale;
  readonly shortLabel: string;
  readonly nativeLabel: string;
}

export const UI_LOCALE_OPTIONS: readonly UiLocaleOption[] = [
  { code: 'pt', shortLabel: 'PT', nativeLabel: 'Português' },
  { code: 'en', shortLabel: 'EN', nativeLabel: 'English' },
  { code: 'es', shortLabel: 'ES', nativeLabel: 'Español' },
  { code: 'fr', shortLabel: 'FR', nativeLabel: 'Français' },
  { code: 'zh', shortLabel: 'ZH', nativeLabel: '中文' },
  { code: 'ja', shortLabel: 'JA', nativeLabel: '日本語' },
];

export interface TranslationDictionary {
  readonly app: {
    readonly pageTitle: string;
    readonly skipToContent: string;
    readonly navAriaLabel: string;
    readonly explore: string;
    readonly submitIdea: string;
    readonly languageSwitcherLabel: string;
    readonly menuOpenLabel: string;
    readonly menuCloseLabel: string;
  };
  readonly categories: {
    readonly Site: string;
    readonly YouTubeNiche: string;
    readonly WorkModel: string;
    readonly RisingField: string;
    readonly InternationalAdaptation: string;
  };
  readonly statuses: {
    readonly PendingReview: string;
    readonly Curated: string;
    readonly Duplicate: string;
    readonly Rejected: string;
    readonly Archived: string;
  };
  readonly origin: {
    readonly human: string;
    readonly radar: string;
  };
  readonly explore: {
    readonly eyebrow: string;
    readonly title: string;
    readonly subtitle: string;
    readonly ctaSubmit: string;
    readonly filtersRegionLabel: string;
    readonly searchLabel: string;
    readonly searchPlaceholder: string;
    readonly languageFilterLabel: string;
    readonly allLanguages: string;
    readonly statusFilterLabel: string;
    readonly allStatuses: string;
    readonly sortLabel: string;
    readonly sortRecent: string;
    readonly sortMostLiked: string;
    readonly categoryGroupLabel: string;
    readonly allCategories: string;
    readonly statusLoading: string;
    readonly countSingle: string;
    readonly countPlural: string;
    readonly countEmpty: string;
    readonly countError: string;
    readonly clearFilters: string;
    readonly loadingAria: string;
    readonly errorTitle: string;
    readonly errorFallback: string;
    readonly retry: string;
    readonly emptyTitle: string;
    readonly emptyFiltered: string;
    readonly emptyInitial: string;
    readonly paginationAria: string;
    readonly previousPage: string;
    readonly nextPage: string;
    readonly pageInfo: string;
  };
  readonly card: {
    readonly countryAria: string;
    readonly languageAria: string;
    readonly originalLabel: string;
    readonly tagsAria: string;
    readonly moreTagsAria: string;
    readonly likeAria: string;
    readonly unlikeAria: string;
    readonly commentsAria: string;
    readonly potentialAria: string;
    readonly shareAria: string;
    readonly openDetail: string;
  };
  readonly submit: {
    readonly eyebrow: string;
    readonly title: string;
    readonly subtitle: string;
    readonly backToArchive: string;
    readonly successPrefix: string;
    readonly viewCreated: string;
    readonly errorFallback: string;
    readonly rawContentLabel: string;
    readonly rawContentHint: string;
    readonly rawContentPlaceholder: string;
    readonly rawContentRequired: string;
    readonly rawContentMinLength: string;
    readonly rawContentMaxLength: string;
    readonly rawContentInvalid: string;
    readonly declaredLanguageLabel: string;
    readonly declaredLanguageHint: string;
    readonly autoDetectOption: string;
    readonly customLanguageOption: string;
    readonly customLanguagePlaceholder: string;
    readonly customLanguageRequired: string;
    readonly customLanguageInvalid: string;
    readonly referenceUrlLabel: string;
    readonly referenceUrlHint: string;
    readonly referenceUrlPlaceholder: string;
    readonly referenceUrlInvalid: string;
    readonly referenceUrlGeneric: string;
    readonly authorNotesLabel: string;
    readonly authorNotesHint: string;
    readonly authorNotesPlaceholder: string;
    readonly authorNotesMaxLength: string;
    readonly legalNoticePrefix: string;
    readonly termsLink: string;
    readonly andWord: string;
    readonly privacyLink: string;
    readonly cancel: string;
    readonly submitting: string;
    readonly submitButton: string;
  };
  readonly detail: {
    readonly regionAria: string;
    readonly secondaryNavAria: string;
    readonly backToArchive: string;
    readonly submitNew: string;
    readonly loadingAria: string;
    readonly errorTitle: string;
    readonly errorFallback: string;
    readonly invalidId: string;
    readonly retry: string;
    readonly returnArchive: string;
    readonly likeSingular: string;
    readonly likePlural: string;
    readonly likeAria: string;
    readonly unlikeAria: string;
    readonly shareButton: string;
    readonly nicheLabel: string;
    readonly commentSingular: string;
    readonly commentPlural: string;
    readonly createdAtLabel: string;
    readonly updatedAtLabel: string;
    readonly normalizedTitle: string;
    readonly workingLangPill: string;
    readonly tagsAria: string;
    readonly originalPanelTitle: string;
    readonly originalLangPill: string;
    readonly originalTitleCaption: string;
    readonly originalContentCaption: string;
    readonly signalsTitle: string;
    readonly potentialLabel: string;
    readonly potentialAria: string;
    readonly validationLabel: string;
    readonly validationAria: string;
    readonly referenceUrlCaption: string;
    readonly sourceIdentifierCaption: string;
    readonly duplicateOfCaption: string;
    readonly commentsTitle: string;
    readonly commentErrorFallback: string;
    readonly commentAuthorLabel: string;
    readonly commentAuthorPlaceholder: string;
    readonly commentLangLabel: string;
    readonly commentLangUnset: string;
    readonly commentContentLabel: string;
    readonly commentContentPlaceholder: string;
    readonly commentContentError: string;
    readonly commentPosting: string;
    readonly commentSubmit: string;
    readonly commentsEmpty: string;
    readonly translationsTitle: string;
  };
  readonly toasts: {
    readonly regionLabel: string;
    readonly closeLabel: string;
    readonly likeError: string;
    readonly shareCopied: string;
    readonly shareFallback: string;
  };
  readonly footer: {
    readonly tagline: string;
    readonly privacy: string;
    readonly cookies: string;
    readonly terms: string;
    readonly manageCookies: string;
  };
  readonly cookiesBanner: {
    readonly title: string;
    readonly description: string;
    readonly acceptAll: string;
    readonly rejectNonEssential: string;
    readonly managePreferences: string;
    readonly modalTitle: string;
    readonly modalIntro: string;
    readonly essentialTitle: string;
    readonly essentialDesc: string;
    readonly alwaysActive: string;
    readonly preferencesTitle: string;
    readonly preferencesDesc: string;
    readonly analyticsTitle: string;
    readonly analyticsDesc: string;
    readonly savePreferences: string;
    readonly close: string;
    readonly savedToast: string;
  };
  readonly legal: {
    readonly backToArchive: string;
    readonly lastUpdated: string;
    readonly privacyTitle: string;
    readonly privacySubtitle: string;
    readonly privacyDataTitle: string;
    readonly privacyDataBody: string;
    readonly privacyPurposeTitle: string;
    readonly privacyPurposeItems: readonly string[];
    readonly privacyProcessorsTitle: string;
    readonly privacyProcessorsBody: string;
    readonly privacyRetentionTitle: string;
    readonly privacyRetentionBody: string;
    readonly privacyRightsTitle: string;
    readonly privacyRightsItems: readonly string[];
    readonly privacyContactTitle: string;
    readonly privacyContactBody: string;
    readonly cookiesTitle: string;
    readonly cookiesSubtitle: string;
    readonly cookiesWhatTitle: string;
    readonly cookiesWhatBody: string;
    readonly cookiesCategoriesTitle: string;
    readonly cookiesScriptRule: string;
    readonly cookiesManageButton: string;
    readonly termsTitle: string;
    readonly termsSubtitle: string;
    readonly termsScopeTitle: string;
    readonly termsScopeBody: string;
    readonly termsRulesTitle: string;
    readonly termsRulesItems: readonly string[];
    readonly termsCurationTitle: string;
    readonly termsCurationBody: string;
    readonly termsLiabilityTitle: string;
    readonly termsLiabilityBody: string;
  };
  readonly httpErrors: {
    readonly offlineTitle: string;
    readonly offlineDetail: string;
    readonly timeoutTitle: string;
    readonly timeoutDetail: string;
    readonly unexpectedTitle: string;
    readonly unexpectedDetail: string;
    readonly status400Title: string;
    readonly status400Detail: string;
    readonly status401Title: string;
    readonly status401Detail: string;
    readonly status403Title: string;
    readonly status403Detail: string;
    readonly status404Title: string;
    readonly status404Detail: string;
    readonly status409Title: string;
    readonly status409Detail: string;
    readonly status429Title: string;
    readonly status429Detail: string;
    readonly status500Title: string;
    readonly status500Detail: string;
    readonly genericTitle: string;
    readonly genericDetail: string;
  };
}
