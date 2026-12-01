import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { I18nService } from '../../core/i18n/i18n.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { ToastTone, ToastService } from '../../core/services/toast.service';
import { IconComponent } from '../ui/icon/icon.component';
import { IconName } from '../ui/icon/icon-registry';

@Component({
  selector: 'app-toast-container',
  imports: [IconComponent, TranslatePipe],
  template: `
    @if (toastService.toasts().length > 0) {
      <div class="toast-region" role="region" [attr.aria-label]="'toasts.regionLabel' | t">
        @for (toast of toastService.toasts(); track toast.id) {
          <div
            class="toast-item"
            [class.toast-item--error]="toast.tone === 'error'"
            [class.toast-item--warning]="toast.tone === 'warning'"
            [class.toast-item--success]="toast.tone === 'success'"
            [class.toast-item--info]="toast.tone === 'info'"
            [attr.role]="toast.tone === 'error' ? 'alert' : 'status'"
            [attr.aria-live]="toast.tone === 'error' ? 'assertive' : 'polite'"
          >
            <app-icon [name]="iconForTone(toast.tone)" [size]="16" />
            <span class="toast-item__message">{{ toast.message }}</span>
            <button
              type="button"
              class="toast-item__close"
              [attr.aria-label]="'toasts.closeLabel' | t"
              (click)="toastService.dismiss(toast.id)"
            >
              <app-icon name="x" [size]="16" />
            </button>
          </div>
        }
      </div>
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ToastContainerComponent {
  protected readonly toastService = inject(ToastService);
  protected readonly i18n = inject(I18nService);

  protected iconForTone(tone: ToastTone): IconName {
    switch (tone) {
      case 'success':
        return 'check-circle-2';
      case 'warning':
      case 'error':
        return 'alert-triangle';
      default:
        return 'sparkles';
    }
  }
}
