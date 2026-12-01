import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError, timeout, TimeoutError } from 'rxjs';
import { I18nService } from '../i18n/i18n.service';
import { PT_TRANSLATIONS } from '../i18n/locales/pt';
import { ToastService } from '../services/toast.service';

export interface ProblemDetailsPayload {
  readonly type?: string;
  readonly title?: string;
  readonly status?: number;
  readonly detail?: string;
  readonly instance?: string;
  readonly traceId?: string;
  readonly errors?: Readonly<Record<string, readonly string[]>>;
}

export class NormalizedApiError extends Error {
  readonly status: number;
  readonly title: string;
  readonly detail: string;
  readonly traceId?: string;
  readonly validationErrors?: Readonly<Record<string, readonly string[]>>;

  constructor(params: {
    status: number;
    title: string;
    detail: string;
    traceId?: string;
    validationErrors?: Readonly<Record<string, readonly string[]>>;
  }) {
    super(params.detail || params.title);
    this.name = 'NormalizedApiError';
    this.status = params.status;
    this.title = params.title;
    this.detail = params.detail;
    this.traceId = params.traceId;
    this.validationErrors = params.validationErrors;
  }
}

export function normalizeHttpError(error: unknown, i18n?: I18nService): NormalizedApiError {
  if (error instanceof NormalizedApiError) {
    return error;
  }

  const messages = i18n ? i18n.dictionary().httpErrors : PT_TRANSLATIONS.httpErrors;

  if (error instanceof TimeoutError) {
    return new NormalizedApiError({
      status: 408,
      title: messages.timeoutTitle,
      detail: messages.timeoutDetail,
    });
  }

  if (error instanceof HttpErrorResponse) {
    const status = error.status ?? 0;

    if (status === 0) {
      return new NormalizedApiError({
        status: 0,
        title: messages.offlineTitle,
        detail: messages.offlineDetail,
      });
    }

    const body = isRecord(error.error) ? (error.error as ProblemDetailsPayload) : null;
    const validationSummary = extractValidationMessages(body?.errors);
    const title = body?.title || defaultTitleForStatus(status, messages);
    const detail =
      validationSummary ||
      body?.detail ||
      (typeof error.error === 'string' && error.error.trim().length > 0 ? error.error : null) ||
      defaultDetailForStatus(status, messages);

    return new NormalizedApiError({
      status,
      title,
      detail,
      traceId: body?.traceId,
      validationErrors: body?.errors,
    });
  }

  return new NormalizedApiError({
    status: 0,
    title: messages.unexpectedTitle,
    detail: error instanceof Error ? error.message : messages.unexpectedDetail,
  });
}

export function extractApiErrorMessage(error: unknown, fallback: string): string {
  if (error instanceof NormalizedApiError) {
    return error.detail || error.title || fallback;
  }
  const normalized = normalizeHttpError(error);
  return normalized.detail || fallback;
}

const REQUEST_TIMEOUT_MS = 15_000;

export const apiHttpInterceptor: HttpInterceptorFn = (req, next) => {
  const i18n = inject(I18nService);
  const toastService = inject(ToastService);
  const acceptLanguage = i18n.locale() || resolveNavigatorLanguage();

  const headers = req.headers.has('Accept-Language')
    ? req.headers
    : req.headers.set('Accept-Language', acceptLanguage);

  const enrichedReq = req.clone({ headers });

  return next(enrichedReq).pipe(
    timeout(REQUEST_TIMEOUT_MS),
    catchError((err: unknown) => {
      const normalized = normalizeHttpError(err, i18n);

      if (
        normalized.status === 0 ||
        normalized.status === 401 ||
        normalized.status === 403 ||
        normalized.status === 408 ||
        normalized.status === 429 ||
        normalized.status >= 500
      ) {
        toastService.error(normalized.detail || normalized.title);
      }

      return throwError(() => normalized);
    })
  );
};

function resolveNavigatorLanguage(): string {
  if (typeof navigator !== 'undefined' && navigator.language) {
    return navigator.language;
  }
  return 'pt';
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

function extractValidationMessages(
  errors: Readonly<Record<string, readonly string[]>> | undefined
): string | null {
  if (!errors) {
    return null;
  }
  const messages = Object.values(errors)
    .flat()
    .map((msg) => msg.trim())
    .filter((msg) => msg.length > 0);
  return messages.length > 0 ? messages.join(' ') : null;
}

function defaultTitleForStatus(
  status: number,
  messages: typeof PT_TRANSLATIONS.httpErrors
): string {
  switch (status) {
    case 400:
      return messages.status400Title;
    case 401:
      return messages.status401Title;
    case 403:
      return messages.status403Title;
    case 404:
      return messages.status404Title;
    case 408:
      return messages.timeoutTitle;
    case 409:
      return messages.status409Title;
    case 429:
      return messages.status429Title;
    default:
      return status >= 500 ? messages.status500Title : messages.genericTitle;
  }
}

function defaultDetailForStatus(
  status: number,
  messages: typeof PT_TRANSLATIONS.httpErrors
): string {
  switch (status) {
    case 400:
      return messages.status400Detail;
    case 401:
      return messages.status401Detail;
    case 403:
      return messages.status403Detail;
    case 404:
      return messages.status404Detail;
    case 408:
      return messages.timeoutDetail;
    case 409:
      return messages.status409Detail;
    case 429:
      return messages.status429Detail;
    default:
      return status >= 500 ? messages.status500Detail : messages.genericDetail;
  }
}
