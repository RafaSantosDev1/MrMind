import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { ICON_REGISTRY, IconName } from './icon-registry';

export type IconSize = 16 | 20 | 24;

@Component({
  selector: 'app-icon',
  template: `
    <svg
      class="app-icon"
      xmlns="http://www.w3.org/2000/svg"
      viewBox="0 0 24 24"
      [attr.width]="size()"
      [attr.height]="size()"
      [attr.fill]="filled() ? 'currentColor' : 'none'"
      stroke="currentColor"
      stroke-width="2"
      stroke-linecap="round"
      stroke-linejoin="round"
      [attr.aria-hidden]="label() ? null : 'true'"
      [attr.role]="label() ? 'img' : null"
      [attr.aria-label]="label() ?? null"
      focusable="false"
    >
      @for (d of geometry().paths ?? []; track $index) {
        <path [attr.d]="d" />
      }
      @for (c of geometry().circles ?? []; track $index) {
        <circle [attr.cx]="c.cx" [attr.cy]="c.cy" [attr.r]="c.r" />
      }
      @for (r of geometry().rects ?? []; track $index) {
        <rect
          [attr.x]="r.x"
          [attr.y]="r.y"
          [attr.width]="r.width"
          [attr.height]="r.height"
          [attr.rx]="r.rx ?? null"
        />
      }
      @for (l of geometry().lines ?? []; track $index) {
        <line [attr.x1]="l.x1" [attr.y1]="l.y1" [attr.x2]="l.x2" [attr.y2]="l.y2" />
      }
    </svg>
  `,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      flex-shrink: 0;
      line-height: 0;
    }

    .app-icon {
      display: block;
      flex-shrink: 0;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class IconComponent {
  readonly name = input.required<IconName>();
  readonly size = input<IconSize>(16);
  readonly filled = input(false);
  readonly label = input<string | null>(null);

  protected readonly geometry = computed(() => ICON_REGISTRY[this.name()]);
}
