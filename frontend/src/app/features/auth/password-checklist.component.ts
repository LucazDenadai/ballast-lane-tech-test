import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { checkPassword } from './password-policy';

/** The password rules as a live checklist while typing (ADR-0005). Presentational: inputs only. */
@Component({
  selector: 'app-password-checklist',
  imports: [MatIconModule],
  template: `
    <ul id="password-rules" aria-label="Password rules">
      @for (rule of rules(); track rule.label) {
        <li [class.met]="rule.met">
          <mat-icon aria-hidden="true">{{
            rule.met ? 'check_circle' : 'radio_button_unchecked'
          }}</mat-icon>
          {{ rule.label }}
          <span class="visually-hidden">({{ rule.met ? 'met' : 'not met' }})</span>
        </li>
      }
    </ul>
  `,
  styles: `
    ul {
      list-style: none;
      margin: 0 0 8px;
      padding: 0;
      font: var(--mat-sys-body-small);
      color: var(--mat-sys-on-surface-variant);
    }
    li {
      display: flex;
      align-items: center;
      gap: 6px;
    }
    li.met {
      color: var(--mat-sys-primary);
    }
    mat-icon {
      font-size: 18px;
      width: 18px;
      height: 18px;
    }
    .visually-hidden {
      position: absolute;
      width: 1px;
      height: 1px;
      overflow: hidden;
      clip-path: inset(50%);
      white-space: nowrap;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PasswordChecklistComponent {
  readonly password = input.required<string>();
  readonly email = input.required<string>();

  protected readonly rules = computed(() => checkPassword(this.password(), this.email()));
}
