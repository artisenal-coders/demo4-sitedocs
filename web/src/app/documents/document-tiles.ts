import { DatePipe } from '@angular/common'
import { ChangeDetectionStrategy, Component, input } from '@angular/core'
import { SiteDocument } from '../core/models'
import { FileThumb } from '../ui/file-thumb'
import { StatusPill } from '../ui/status-pill'
import { DocumentActions } from './document-actions'

@Component({
  selector: 'app-document-tiles',
  imports: [DatePipe, FileThumb, StatusPill, DocumentActions],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <ul class="tiles">
      @for (doc of documents(); track doc.id) {
        <li class="tile">
          <app-file-thumb [fileName]="doc.originalFileName" />
          <div class="tile-body">
            <h3 class="tile-title" [title]="doc.title">{{ doc.title }}</h3>
            <p class="tile-meta">{{ doc.category }} · {{ doc.uploadedAtUtc | date: 'd MMM y' }}</p>
            <app-status-pill [status]="doc.status" />
          </div>
          <app-document-actions [doc]="doc" />
        </li>
      }
    </ul>
  `
})
export class DocumentTiles {
  readonly documents = input.required<SiteDocument[]>()
}
