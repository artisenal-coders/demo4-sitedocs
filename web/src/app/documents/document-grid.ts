import { DatePipe } from '@angular/common'
import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core'
import { DocumentsApi } from '../core/documents-api'
import { formatBytes } from '../core/format'
import { SiteDocument } from '../core/models'
import { StatusPill } from '../ui/status-pill'
import { DocumentActions } from './document-actions'

@Component({
  selector: 'app-document-grid',
  imports: [DatePipe, StatusPill, DocumentActions],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="table-scroll">
      <table class="grid">
        <caption class="sr-only">Documents</caption>
        <thead>
          <tr>
            <th scope="col">Title</th>
            <th scope="col">Folder</th>
            <th scope="col">Status</th>
            <th scope="col" class="num">Size</th>
            <th scope="col" class="num">Uploaded</th>
            <th scope="col"><span class="sr-only">Actions</span></th>
          </tr>
        </thead>
        <tbody>
          @for (doc of documents(); track doc.id) {
            <tr>
              <td><a class="link" [href]="api.fileUrl(doc.id)">{{ doc.title }}</a></td>
              <td>{{ doc.category }}</td>
              <td><app-status-pill [status]="doc.status" /></td>
              <td class="num">{{ size(doc.sizeBytes) }}</td>
              <td class="num">{{ doc.uploadedAtUtc | date: 'dd/MM/yyyy' }}</td>
              <td><app-document-actions [doc]="doc" /></td>
            </tr>
          }
        </tbody>
      </table>
    </div>
  `
})
export class DocumentGrid {
  readonly documents = input.required<SiteDocument[]>()
  protected readonly api = inject(DocumentsApi)
  protected readonly size = formatBytes
}
