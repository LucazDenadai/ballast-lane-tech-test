import { ChangeDetectionStrategy, Component } from '@angular/core';

/** Placeholder route target; the board itself is built in #29. */
@Component({
  selector: 'app-board-page',
  template: '<p>Your tasks will appear here.</p>',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BoardPage {}
