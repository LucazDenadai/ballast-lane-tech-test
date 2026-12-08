import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import {
  CONFIRM_DIALOG_MESSAGE_ID,
  ConfirmDialogComponent,
  ConfirmDialogData,
} from './confirm-dialog.component';

describe('ConfirmDialogComponent', () => {
  const dialogRef = { close: vi.fn() };

  async function render() {
    vi.clearAllMocks();
    const data: ConfirmDialogData = {
      title: 'Delete task?',
      message: 'It cannot be undone.',
      confirm: 'Delete',
    };
    await TestBed.configureTestingModule({
      imports: [ConfirmDialogComponent],
      providers: [
        { provide: MatDialogRef, useValue: dialogRef },
        { provide: MAT_DIALOG_DATA, useValue: data },
      ],
    }).compileComponents();
    const fixture = TestBed.createComponent(ConfirmDialogComponent);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const button = (text: string) =>
      Array.from(element.querySelectorAll('button')).find((b) => b.textContent?.trim() === text)!;
    return { element, button };
  }

  it('shows the question and closes with true on confirm', async () => {
    const { element, button } = await render();

    expect(element.querySelector('h2')?.textContent).toContain('Delete task?');
    expect(element.querySelector(`#${CONFIRM_DIALOG_MESSAGE_ID}`)?.textContent).toContain(
      'It cannot be undone.',
    );
    button('Delete').click();

    expect(dialogRef.close).toHaveBeenCalledWith(true);
  });

  it('closes with false on cancel', async () => {
    const { button } = await render();

    button('Cancel').click();

    expect(dialogRef.close).toHaveBeenCalledWith(false);
  });
});
