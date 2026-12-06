import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core'
import { STATUS_LABEL } from '../core/format'
import { DocumentStatus } from '../core/models'

/** Status = colour AND text, never colour alone. */
@Component({
  selector: 'app-status-pill',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<span class="pill" [attr.data-status]="status()">{{ label() }}</span>`
})
export class StatusPill {
  readonly status = input.required<DocumentStatus>()
  protected readonly label = computed(() => STATUS_LABEL[this.status()])
}
