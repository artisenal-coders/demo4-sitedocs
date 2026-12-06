import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core'
import { DocumentsApi } from '../core/documents-api'
import { STATUS_ACTION } from '../core/format'
import { DocumentStatus, SiteDocument } from '../core/models'
import { Icon } from '../ui/icon'
import { DocumentsStore } from './documents-store'

/** Download / status / delete for one document. Shared by tile and grid views (DRY). */
@Component({
  selector: 'app-document-actions',
  imports: [Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="doc-actions">
      <a class="icon-btn" [href]="api.fileUrl(doc().id)" [attr.aria-label]="'Download ' + doc().title" title="Download">
        <app-icon name="download" [size]="16" />
      </a>
      @if (doc().allowedNextStatuses.length) {
        <label class="sr-only" [for]="'status-' + doc().id">Change status of {{ doc().title }}</label>
        <select class="select-sm" [id]="'status-' + doc().id" (change)="onStatus($event)">
          <option value="" selected>Change status…</option>
          @for (s of doc().allowedNextStatuses; track s) {
            <option [value]="s">{{ actionLabel(s) }}</option>
          }
        </select>
      }
      <button type="button" class="icon-btn icon-btn-danger" (click)="onDelete()"
              [attr.aria-label]="'Delete ' + doc().title" title="Delete">
        <app-icon name="trash" [size]="16" />
      </button>
    </div>
  `
})
export class DocumentActions {
  readonly doc = input.required<SiteDocument>()
  protected readonly api = inject(DocumentsApi)
  private readonly store = inject(DocumentsStore)

  protected actionLabel(status: DocumentStatus): string {
    return STATUS_ACTION[status]
  }

  protected onStatus(event: Event): void {
    const select = event.target as HTMLSelectElement
    const status = select.value as DocumentStatus | ''
    select.value = ''
    if (status) this.store.changeStatus(this.doc(), status)
  }

  protected onDelete(): void {
    // Hard to undo: confirm at the point of consequence.
    if (confirm(`Delete "${this.doc().title}"? This removes the file and cannot be undone.`)) {
      this.store.remove(this.doc())
    }
  }
}
