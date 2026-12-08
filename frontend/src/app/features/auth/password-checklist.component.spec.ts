import { TestBed } from '@angular/core/testing';
import { PasswordChecklistComponent } from './password-checklist.component';

describe('PasswordChecklistComponent', () => {
  it('marks each rule as met or not met as the password changes', async () => {
    const fixture = TestBed.createComponent(PasswordChecklistComponent);
    fixture.componentRef.setInput('password', 'abc');
    fixture.componentRef.setInput('email', 'ana@x.dev');
    await fixture.whenStable();
    const items = () =>
      Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('li')).map((li) => ({
        // The icon's ligature name is not part of the rule's text.
        text: li.textContent
          ?.replace(li.querySelector('mat-icon')?.textContent ?? '', '')
          .replace(/\s+/g, ' ')
          .trim(),
        met: li.classList.contains('met'),
      }));

    expect(items()).toContainEqual({ text: 'A lower-case letter (met)', met: true });
    expect(items()).toContainEqual({ text: 'A digit (not met)', met: false });

    fixture.componentRef.setInput('password', 'abc1');
    await fixture.whenStable();

    expect(items()).toContainEqual({ text: 'A digit (met)', met: true });
  });
});
