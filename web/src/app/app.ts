import { ChangeDetectionStrategy, Component, inject, OnInit, viewChild } from '@angular/core'
import { formatBytes, STATUS_LABEL } from './core/format'
import { DocumentStatus, STATUSES } from './core/models'
import { DocumentGrid } from './documents/document-grid'
import { DocumentTiles } from './documents/document-tiles'
import { DocumentsStore } from './documents/documents-store'
import { FolderTree } from './documents/folder-tree'
import { UploadDialog } from './documents/upload-dialog'
import { Icon } from './ui/icon'

/** The one page. Composes the parts; holds no logic of its own beyond wiring to the store. */
@Component({
  selector: 'app-root',
  imports: [Icon, FolderTree, DocumentTiles, DocumentGrid, UploadDialog],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <a class="skip-link" href="#main">Skip to documents</a>

    <header class="topbar">
      <span class="wordmark">SITEDOCS</span>
      <span class="topbar-spacer"></span>
      <span class="org">Demo Corp</span>
      <span class="menu-chip" aria-hidden="true"><app-icon name="menu" [size]="18" /></span>
    </header>

    <div class="subbar">
      <h1>Documents</h1>
      <span class="project">Gateway Tower</span>
    </div>

    <div class="toolbar">
      <button type="button" class="btn btn-primary" (click)="upload().open(store.filter().category)">
        <app-icon name="upload" [size]="16" /> Upload Documents
      </button>
      <ul class="stats" aria-label="Register summary">
        <li><span class="stat-value">{{ store.summary()?.total ?? 0 }}</span> documents</li>
        @for (s of reviewStatuses; track s) {
          <li>
            <button type="button" class="stat-btn" [attr.aria-pressed]="store.filter().status === s"
                    (click)="toggleStatus(s)">
              <span class="stat-value">{{ store.statusCount()(s) }}</span> {{ label(s) }}
            </button>
          </li>
        }
        <li><span class="stat-value">{{ bytes(store.summary()?.totalBytes ?? 0) }}</span> stored</li>
      </ul>
    </div>

    <div class="workspace">
      <aside class="sidebar" aria-label="Folders">
        <div class="tabs" role="presentation"><span class="tab tab-current">Documents</span></div>
        <app-folder-tree [summary]="store.summary()" [selected]="store.filter().category"
                         (select)="store.selectFolder($event)" />
      </aside>

      <main id="main" class="content">
        <div class="content-bar">
          <div class="search">
            <label for="search" class="sr-only">Search documents</label>
            <app-icon name="search" [size]="16" />
            <input id="search" type="search" placeholder="Search…" autocomplete="off"
                   (input)="store.search($any($event.target).value)" />
          </div>
          @if (store.filter().status; as s) {
            <button type="button" class="chip" (click)="store.selectStatus(null)">
              {{ label(s) }} <app-icon name="x" [size]="14" /><span class="sr-only">Clear status filter</span>
            </button>
          }
          <span class="content-bar-spacer"></span>
          <button type="button" class="icon-btn" (click)="store.refresh()" aria-label="Refresh" title="Refresh">
            <app-icon name="refresh" [size]="16" />
          </button>
          <div class="segmented" role="group" aria-label="View">
            <button type="button" [attr.aria-pressed]="store.view() === 'grid'" (click)="store.view.set('grid')">Grid</button>
            <button type="button" [attr.aria-pressed]="store.view() === 'tile'" (click)="store.view.set('tile')">Tile</button>
          </div>
        </div>

        <p class="status-line" aria-live="polite">
          @if (store.error()) { <span class="error">{{ store.error() }}</span> }
          @else if (store.loading()) { <span class="hint">Loading…</span> }
          @else { <span class="hint">{{ store.page().total }} {{ store.page().total === 1 ? 'document' : 'documents' }}</span> }
        </p>

        @if (!store.loading() && store.page().items.length === 0 && !store.error()) {
          <div class="empty">
            <app-icon name="folder" [size]="32" />
            <p>No documents here yet.</p>
            <button type="button" class="btn btn-primary" (click)="upload().open(store.filter().category)">Upload Documents</button>
          </div>
        } @else if (store.view() === 'tile') {
          <app-document-tiles [documents]="store.page().items" />
        } @else {
          <app-document-grid [documents]="store.page().items" />
        }

        @if (store.totalPages() > 1) {
          <nav class="pager" aria-label="Pages">
            <button type="button" class="btn btn-secondary" [disabled]="store.filter().page <= 1"
                    (click)="store.goToPage(store.filter().page - 1)">Previous</button>
            <span class="hint">Page {{ store.filter().page }} of {{ store.totalPages() }}</span>
            <button type="button" class="btn btn-secondary" [disabled]="store.filter().page >= store.totalPages()"
                    (click)="store.goToPage(store.filter().page + 1)">Next</button>
          </nav>
        }
      </main>
    </div>

    <app-upload-dialog />
  `
})
export class App implements OnInit {
  protected readonly store = inject(DocumentsStore)
  protected readonly upload = viewChild.required(UploadDialog)
  protected readonly reviewStatuses = STATUSES.filter((s) => s !== 'Draft')
  protected readonly bytes = formatBytes

  ngOnInit(): void {
    this.store.init()
  }

  protected label(status: DocumentStatus): string {
    return STATUS_LABEL[status]
  }

  protected toggleStatus(status: DocumentStatus): void {
    this.store.selectStatus(this.store.filter().status === status ? null : status)
  }
}
