import { HttpEventType, provideHttpClient } from '@angular/common/http'
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing'
import { TestBed } from '@angular/core/testing'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import { makeDocument, makePage, RULES, SUMMARY } from '../testing/fixtures'
import { DocumentsStore } from './documents-store'

describe('DocumentsStore', () => {
  let store: DocumentsStore
  let http: HttpTestingController

  const flushRefresh = (page = makePage()) => {
    http.expectOne((r) => r.url === '/api/documents').flush(page)
    http.expectOne('/api/documents/summary').flush(SUMMARY)
  }

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] })
    store = TestBed.inject(DocumentsStore)
    http = TestBed.inject(HttpTestingController)
  })

  afterEach(() => http.verify())

  it('init loads upload rules, the first page and the summary', () => {
    store.init()
    http.expectOne('/api/documents/upload-rules').flush(RULES)
    flushRefresh()

    expect(store.rules()).toEqual(RULES)
    expect(store.page().items).toHaveLength(1)
    expect(store.statusCount()('InReview')).toBe(1)
    expect(store.loading()).toBe(false)
  })

  it('selecting a folder filters by category and resets to page 1', () => {
    store.goToPage(1)
    http.expectOne((r) => r.url === '/api/documents').flush(makePage())

    store.selectFolder('Structural')

    const req = http.expectOne((r) => r.url === '/api/documents')
    expect(req.request.params.get('category')).toBe('Structural')
    expect(req.request.params.get('page')).toBe('1')
    req.flush(makePage([]))
    expect(store.filter().category).toBe('Structural')
  })

  it('shows the server message when a status change is refused', () => {
    store.changeStatus(makeDocument(), 'Reviewed')

    http.expectOne('/api/documents/doc-1/status').flush(
      { title: 'Conflict', detail: 'A Draft document cannot move to Reviewed.' },
      { status: 409, statusText: 'Conflict' }
    )

    expect(store.error()).toBe('A Draft document cannot move to Reviewed.')
  })

  it('uploads files one at a time, tracks progress, keeps going after a failure, then refreshes', () => {
    const a = new File(['%PDF'], 'a.pdf')
    const b = new File(['%PDF'], 'b.pdf')

    store.upload([a, b], 'Architectural')
    expect(store.uploading()).toBe(true)

    const first = http.expectOne('/api/documents')
    first.event({ type: HttpEventType.UploadProgress, loaded: 50, total: 100 })
    expect(store.uploads()[0].progress).toBe(50)
    first.flush({ title: 'bad' }, { status: 400, statusText: 'Bad Request' })
    expect(store.uploads()[0].state).toBe('failed')

    http.expectOne('/api/documents').flush(makeDocument({ id: 'b' }))
    expect(store.uploads()[1].state).toBe('done')
    expect(store.uploading()).toBe(false)

    flushRefresh() // finalize() refreshes list + summary
  })
})
