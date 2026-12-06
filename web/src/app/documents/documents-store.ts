import { HttpEventType } from '@angular/common/http'
import { computed, DestroyRef, inject, Injectable, signal } from '@angular/core'
import { takeUntilDestroyed } from '@angular/core/rxjs-interop'
import { catchError, concatMap, debounceTime, distinctUntilChanged, EMPTY, finalize, from, of, Subject, switchMap, tap } from 'rxjs'
import { DocumentsApi } from '../core/documents-api'
import { errorMessage } from '../core/format'
import {
  DocumentCategory,
  DocumentFilter,
  DocumentStatus,
  DocumentSummary,
  EMPTY_PAGE,
  PagedResult,
  SiteDocument,
  UploadRules,
  ViewMode
} from '../core/models'

export interface UploadItem {
  id: string
  file: File
  progress: number
  state: 'queued' | 'uploading' | 'done' | 'failed'
  error: string | null
}

/**
 * Page state (the ViewModel). Components read signals and call actions;
 * they never talk to HTTP. DocumentsApi does HTTP; this class decides when.
 */
@Injectable({ providedIn: 'root' })
export class DocumentsStore {
  static readonly PAGE_SIZE = 24

  private readonly api = inject(DocumentsApi)
  private readonly destroyRef = inject(DestroyRef)

  // ---- state ----
  readonly filter = signal<DocumentFilter>({ category: null, status: null, search: '', page: 1 })
  readonly page = signal<PagedResult<SiteDocument>>(EMPTY_PAGE)
  readonly summary = signal<DocumentSummary | null>(null)
  readonly rules = signal<UploadRules | null>(null)
  readonly view = signal<ViewMode>('tile')
  readonly loading = signal(false)
  readonly error = signal<string | null>(null)
  readonly uploads = signal<UploadItem[]>([])

  // ---- derived ----
  readonly totalPages = computed(() => Math.max(1, Math.ceil(this.page().total / DocumentsStore.PAGE_SIZE)))
  readonly uploading = computed(() => this.uploads().some((u) => u.state === 'queued' || u.state === 'uploading'))
  readonly statusCount = computed(() => {
    const counts = new Map(this.summary()?.byStatus.map((s) => [s.key, s.count]))
    return (status: DocumentStatus) => counts.get(status) ?? 0
  })

  private readonly reload$ = new Subject<DocumentFilter>()
  private readonly search$ = new Subject<string>()

  constructor() {
    // switchMap: a newer request cancels the older one, so stale results never land.
    this.reload$
      .pipe(
        tap(() => this.loading.set(true)),
        switchMap((f) =>
          this.api.list(f, DocumentsStore.PAGE_SIZE).pipe(
            catchError((e) => {
              this.error.set(errorMessage(e))
              return of(null)
            })
          )
        ),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe((result) => {
        this.loading.set(false)
        if (result) {
          this.error.set(null)
          this.page.set(result)
        }
      })

    this.search$
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe((search) => this.patchFilter({ search }))
  }

  // ---- actions ----
  init(): void {
    this.api.uploadRules().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (r) => this.rules.set(r),
      error: (e) => this.error.set(errorMessage(e))
    })
    this.refresh()
  }

  refresh(): void {
    this.reload$.next(this.filter())
    this.api.summary().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (s) => this.summary.set(s),
      error: (e) => this.error.set(errorMessage(e))
    })
  }

  selectFolder(category: DocumentCategory | null): void {
    this.patchFilter({ category })
  }

  selectStatus(status: DocumentStatus | null): void {
    this.patchFilter({ status })
  }

  search(term: string): void {
    this.search$.next(term)
  }

  goToPage(page: number): void {
    const clamped = Math.min(Math.max(1, page), this.totalPages())
    this.filter.update((f) => ({ ...f, page: clamped }))
    this.reload$.next(this.filter())
  }

  changeStatus(doc: SiteDocument, status: DocumentStatus): void {
    this.api.changeStatus(doc.id, status).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => this.refresh(), // summary counts change too
      error: (e) => this.error.set(errorMessage(e))
    })
  }

  remove(doc: SiteDocument): void {
    this.api.delete(doc.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => this.refresh(),
      error: (e) => this.error.set(errorMessage(e))
    })
  }

  /** Uploads one file at a time (concatMap): predictable load on the server, clear per-file progress. */
  upload(files: File[], category: DocumentCategory): void {
    const items: UploadItem[] = files.map((file) => ({
      id: crypto.randomUUID(),
      file,
      progress: 0,
      state: 'queued',
      error: null
    }))
    this.uploads.set(items)

    from(items)
      .pipe(
        concatMap((item) => {
          this.updateUpload(item.id, { state: 'uploading' })
          return this.api.upload(item.file, category).pipe(
            tap((event) => {
              if (event.type === HttpEventType.UploadProgress && event.total) {
                this.updateUpload(item.id, { progress: Math.round((event.loaded / event.total) * 100) })
              } else if (event.type === HttpEventType.Response) {
                this.updateUpload(item.id, { state: 'done', progress: 100 })
              }
            }),
            catchError((e) => {
              this.updateUpload(item.id, { state: 'failed', error: errorMessage(e) })
              return EMPTY // one failure does not stop the rest of the queue
            })
          )
        }),
        finalize(() => this.refresh()),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe()
  }

  clearUploads(): void {
    this.uploads.set([])
  }

  private patchFilter(change: Partial<DocumentFilter>): void {
    this.filter.update((f) => ({ ...f, ...change, page: 1 }))
    this.reload$.next(this.filter())
  }

  private updateUpload(id: string, change: Partial<UploadItem>): void {
    this.uploads.update((list) => list.map((u) => (u.id === id ? { ...u, ...change } : u)))
  }
}
