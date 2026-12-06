import { ChangeDetectionStrategy, Component, computed, ElementRef, inject, signal, viewChild } from '@angular/core'
import { FormsModule } from '@angular/forms'
import { formatBytes } from '../core/format'
import { CATEGORIES, DocumentCategory } from '../core/models'
import { checkFile } from '../core/upload-check'
import { Icon } from '../ui/icon'
import { DocumentsStore } from './documents-store'

interface PickedFile {
  file: File
  error: string | null
}

/** Native <dialog>: focus trap, Escape and focus return come from the platform. */
@Component({
  selector: 'app-upload-dialog',
  imports: [FormsModule, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <dialog #dialog class="dialog" aria-labelledby="upload-title" (close)="onClosed()">
      <header class="dialog-head">
        <h2 id="upload-title">Upload documents</h2>
        <button type="button" class="icon-btn" (click)="close()" aria-label="Close"><app-icon name="x" /></button>
      </header>

      <div class="dialog-body">
        <div class="field">
          <label for="upload-folder">Folder</label>
          <select id="upload-folder" [(ngModel)]="category" name="folder" [disabled]="store.uploading()">
            @for (c of categories; track c) { <option [ngValue]="c">{{ c }}</option> }
          </select>
        </div>

        <div class="dropzone" [class.dropzone-active]="dragging()"
             (dragover)="onDragOver($event)" (dragleave)="dragging.set(false)" (drop)="onDrop($event)">
          <app-icon name="upload" [size]="32" />
          <p><strong>Drag files here</strong> or</p>
          <label class="btn btn-secondary" for="upload-input">Browse files</label>
          <input id="upload-input" class="sr-only" type="file" multiple [accept]="accept()"
                 (change)="onPick($event)" [disabled]="store.uploading()" />
          <p class="hint">{{ rulesText() }}</p>
        </div>

        @if (store.uploads().length) {
          <ul class="upload-list" aria-label="Upload progress">
            @for (u of store.uploads(); track u.id) {
              <li class="upload-row" [attr.data-state]="u.state">
                <span class="upload-name">{{ u.file.name }}</span>
                @switch (u.state) {
                  @case ('done') { <span class="ok"><app-icon name="check" [size]="16" /> Uploaded</span> }
                  @case ('failed') { <span class="error"><app-icon name="alert" [size]="16" /> {{ u.error }}</span> }
                  @default {
                    <progress max="100" [value]="u.progress" [attr.aria-label]="'Uploading ' + u.file.name"></progress>
                  }
                }
              </li>
            }
          </ul>
        } @else if (picked().length) {
          <ul class="upload-list" aria-label="Selected files">
            @for (p of picked(); track p.file) {
              <li class="upload-row">
                <span class="upload-name">{{ p.file.name }}</span>
                @if (p.error) { <span class="error"><app-icon name="alert" [size]="16" /> {{ p.error }}</span> }
                @else { <span class="hint">{{ size(p.file.size) }}</span> }
              </li>
            }
          </ul>
        }
        <p class="sr-only" aria-live="polite">{{ liveStatus() }}</p>
      </div>

      <footer class="dialog-foot">
        <button type="button" class="btn btn-secondary" (click)="close()">{{ finished() ? 'Done' : 'Cancel' }}</button>
        @if (!finished()) {
          <button type="button" class="btn btn-primary" (click)="start()"
                  [disabled]="validFiles().length === 0 || store.uploading()">
            {{ store.uploading() ? 'Uploading…' : uploadLabel() }}
          </button>
        }
      </footer>
    </dialog>
  `
})
export class UploadDialog {
  protected readonly store = inject(DocumentsStore)
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog')

  protected readonly categories = CATEGORIES
  protected category: DocumentCategory = 'Architectural'
  protected readonly picked = signal<PickedFile[]>([])
  protected readonly dragging = signal(false)
  protected readonly size = formatBytes

  protected readonly validFiles = computed(() => this.picked().filter((p) => !p.error).map((p) => p.file))
  protected readonly finished = computed(() => this.store.uploads().length > 0 && !this.store.uploading())
  protected readonly accept = computed(() => this.store.rules()?.allowedExtensions.join(',') ?? '')
  protected readonly uploadLabel = computed(() => {
    const n = this.validFiles().length
    return n === 1 ? 'Upload 1 file' : `Upload ${n} files`
  })
  protected readonly rulesText = computed(() => {
    const r = this.store.rules()
    return r ? `${r.allowedExtensions.join(', ')} · max ${formatBytes(r.maxBytes)} each` : ''
  })
  protected readonly liveStatus = computed(() => {
    const list = this.store.uploads()
    if (!list.length) return ''
    const done = list.filter((u) => u.state === 'done').length
    const failed = list.filter((u) => u.state === 'failed').length
    return `${done} of ${list.length} uploaded${failed ? `, ${failed} failed` : ''}.`
  })

  open(category: DocumentCategory | null): void {
    this.category = category ?? this.category
    this.picked.set([])
    this.store.clearUploads()
    this.dialog().nativeElement.showModal()
  }

  close(): void {
    this.dialog().nativeElement.close()
  }

  protected onClosed(): void {
    if (!this.store.uploading()) this.store.clearUploads()
  }

  protected onPick(event: Event): void {
    const input = event.target as HTMLInputElement
    this.addFiles(Array.from(input.files ?? []))
    input.value = '' // allow picking the same file again
  }

  protected onDragOver(event: DragEvent): void {
    event.preventDefault()
    this.dragging.set(true)
  }

  protected onDrop(event: DragEvent): void {
    event.preventDefault()
    this.dragging.set(false)
    if (!this.store.uploading()) this.addFiles(Array.from(event.dataTransfer?.files ?? []))
  }

  protected start(): void {
    const files = this.validFiles()
    if (files.length) this.store.upload(files, this.category)
  }

  private addFiles(files: File[]): void {
    const rules = this.store.rules()
    this.store.clearUploads()
    this.picked.update((list) => [...list, ...files.map((file) => ({ file, error: checkFile(file, rules) }))])
  }
}
