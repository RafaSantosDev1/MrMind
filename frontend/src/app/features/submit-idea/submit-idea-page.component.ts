import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  ElementRef,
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
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { extractApiErrorMessage } from '../../core/interceptors/api-http.interceptor';
import { IdeasApiService } from '../../core/services/ideas-api.service';
import { formatLanguagePair, getLanguageOptions } from '../../shared/models/idea-display.utils';
import { CreateIdeaSubmissionRequest, IdeaDetail } from '../../shared/models/idea.model';
import { IconComponent } from '../../shared/ui/icon/icon.component';

function trimmedRequiredValidator(minLength: number): ValidatorFn {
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

const CUSTOM_LANGUAGE_SENTINEL = '__custom__';
const ISO_LANGUAGE_PATTERN = /^[a-zA-Z]{2,3}(-[a-zA-Z0-9]{2,8}){0,2}$/;

function optionalHttpUrlValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const raw = typeof control.value === 'string' ? control.value.trim() : '';
    if (raw.length === 0) {
      return null;
    }
    try {
      const parsed = new URL(raw);
      if (parsed.protocol === 'http:' || parsed.protocol === 'https:') {
        return null;
      }
      return { invalidUrl: true };
    } catch {
      return { invalidUrl: true };
    }
  };
}

@Component({
  selector: 'app-submit-idea-page',
  imports: [ReactiveFormsModule, RouterLink, TranslatePipe, IconComponent],
  templateUrl: './submit-idea-page.component.html',
  styleUrl: './submit-idea-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SubmitIdeaPageComponent {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly ideasApi = inject(IdeasApiService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly hostRef = inject(ElementRef<HTMLElement>);
  protected readonly i18n = inject(I18nService);

  protected readonly languageOptions = computed(() => getLanguageOptions(this.i18n.locale()));
  protected readonly customLanguageSentinel = CUSTOM_LANGUAGE_SENTINEL;

  readonly customLanguageCode = signal('');
  readonly customLanguageErrorKey = signal<string | null>(null);
  readonly customLanguageError = computed(() => {
    const key = this.customLanguageErrorKey();
    return key ? this.i18n.t(key) : null;
  });

  readonly form = this.fb.group({
    rawContent: this.fb.control('', [trimmedRequiredValidator(10), Validators.maxLength(8000)]),
    declaredLanguage: this.fb.control(''),
    referenceUrl: this.fb.control('', [optionalHttpUrlValidator(), Validators.maxLength(1000)]),
    authorNotes: this.fb.control('', [Validators.maxLength(2000)]),
  });

  readonly submitted = signal(false);
  readonly submitting = signal(false);
  readonly submitError = signal<string | null>(null);
  readonly createdIdea = signal<IdeaDetail | null>(null);

  isCustomLanguageSelected(): boolean {
    return this.form.controls.declaredLanguage.value === CUSTOM_LANGUAGE_SENTINEL;
  }

  onCustomLanguageInput(value: string): void {
    this.customLanguageCode.set(value);
    if (this.submitted()) {
      this.validateCustomLanguage();
    }
  }

  onDeclaredLanguageChange(): void {
    if (!this.isCustomLanguageSelected()) {
      this.customLanguageCode.set('');
      this.customLanguageErrorKey.set(null);
    }
  }

  isFieldInvalid(controlName: keyof typeof this.form.controls): boolean {
    const control = this.form.controls[controlName];
    return control.invalid && (control.touched || this.submitted());
  }

  getDescribedBy(
    controlName: keyof typeof this.form.controls,
    hintId: string,
    errorId: string
  ): string {
    return this.isFieldInvalid(controlName) ? `${hintId} ${errorId}` : hintId;
  }

  getRawContentErrorMessage(): string {
    const errors = this.form.controls.rawContent.errors;
    if (!errors) {
      return '';
    }
    if (errors['required']) {
      return this.i18n.t('submit.rawContentRequired');
    }
    if (errors['minlength']) {
      return this.i18n.t('submit.rawContentMinLength');
    }
    if (errors['maxlength']) {
      return this.i18n.t('submit.rawContentMaxLength');
    }
    return this.i18n.t('submit.rawContentInvalid');
  }

  getReferenceUrlErrorMessage(): string {
    const errors = this.form.controls.referenceUrl.errors;
    if (!errors) {
      return '';
    }
    if (errors['invalidUrl']) {
      return this.i18n.t('submit.referenceUrlInvalid');
    }
    return this.i18n.t('submit.referenceUrlGeneric');
  }

  onSubmit(): void {
    this.submitted.set(true);
    this.submitError.set(null);
    const customLangValid = this.validateCustomLanguage();

    if (this.form.invalid || !customLangValid) {
      this.form.markAllAsTouched();
      this.focusFirstInvalidField();
      return;
    }

    if (this.submitting()) {
      return;
    }

    const raw = this.form.getRawValue();
    const resolvedLanguage =
      raw.declaredLanguage === CUSTOM_LANGUAGE_SENTINEL
        ? this.customLanguageCode().trim().toLowerCase() || null
        : raw.declaredLanguage.trim() || null;

    const payload: CreateIdeaSubmissionRequest = {
      rawContent: raw.rawContent.trim(),
      declaredLanguage: resolvedLanguage,
      referenceUrl: raw.referenceUrl.trim() || null,
      authorNotes: raw.authorNotes.trim() || null,
    };

    this.submitting.set(true);
    this.createdIdea.set(null);

    this.ideasApi
      .submitIdea(payload)
      .pipe(
        finalize(() => this.submitting.set(false)),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe({
        next: (created) => {
          this.createdIdea.set(created);
          this.submitted.set(false);
          this.customLanguageCode.set('');
          this.customLanguageErrorKey.set(null);
          this.form.reset({
            rawContent: '',
            declaredLanguage: '',
            referenceUrl: '',
            authorNotes: '',
          });
        },
        error: (err: unknown) => {
          this.submitError.set(
            extractApiErrorMessage(err, this.i18n.t('submit.errorFallback'))
          );
        },
      });
  }

  protected formatCategory(idea: IdeaDetail): string {
    return this.i18n.t(`categories.${idea.opportunityType}`);
  }

  protected formatLanguages(idea: IdeaDetail): string {
    return formatLanguagePair(idea.originalLanguage, idea.workingLanguage);
  }

  private validateCustomLanguage(): boolean {
    if (!this.isCustomLanguageSelected()) {
      this.customLanguageErrorKey.set(null);
      return true;
    }

    const code = this.customLanguageCode().trim();
    if (code.length === 0) {
      this.customLanguageErrorKey.set('submit.customLanguageRequired');
      return false;
    }

    if (code.length > 10 || !ISO_LANGUAGE_PATTERN.test(code)) {
      this.customLanguageErrorKey.set('submit.customLanguageInvalid');
      return false;
    }

    this.customLanguageErrorKey.set(null);
    return true;
  }

  private focusFirstInvalidField(): void {
    const el = this.hostRef.nativeElement.querySelector(
      '[aria-invalid="true"], textarea.ng-invalid, input.ng-invalid'
    ) as HTMLElement | null;
    el?.focus();
  }
}
