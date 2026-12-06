import { provideHttpClient } from '@angular/common/http'
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing'
import { TestBed } from '@angular/core/testing'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import { DocumentsApi } from './documents-api'

describe('DocumentsApi', () => {
  let api: DocumentsApi
  let http: HttpTestingController

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] })
    api = TestBed.inject(DocumentsApi)
    http = TestBed.inject(HttpTestingController)
  })

  afterEach(() => http.verify())

  it('sends only the filters that are set', () => {
    api.list({ category: 'Structural', status: null, search: '  footing ', page: 2 }, 24).subscribe()

    const req = http.expectOne((r) => r.url === '/api/documents')
    expect(req.request.params.get('category')).toBe('Structural')
    expect(req.request.params.get('search')).toBe('footing')
    expect(req.request.params.get('page')).toBe('2')
    expect(req.request.params.has('status')).toBe(false)
    req.flush({ items: [], total: 0, page: 2, pageSize: 24 })
  })

  it('posts uploads as multipart form data with progress events', () => {
    const file = new File(['%PDF'], 'plan.pdf', { type: 'application/pdf' })
    api.upload(file, 'Architectural').subscribe()

    const req = http.expectOne('/api/documents')
    const body = req.request.body as FormData
    expect(req.request.method).toBe('POST')
    expect(req.request.reportProgress).toBe(true)
    expect(body.get('file')).toBe(file)
    expect(body.get('category')).toBe('Architectural')
    expect(body.has('title')).toBe(false)
    req.flush({})
  })

  it('patches status with a JSON body', () => {
    api.changeStatus('abc', 'InReview').subscribe()

    const req = http.expectOne('/api/documents/abc/status')
    expect(req.request.method).toBe('PATCH')
    expect(req.request.body).toEqual({ status: 'InReview' })
    req.flush({})
  })
})
