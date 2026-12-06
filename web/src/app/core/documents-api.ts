import { HttpClient, HttpEvent, HttpParams } from '@angular/common/http'
import { inject, Injectable } from '@angular/core'
import { Observable } from 'rxjs'
import {
  DocumentCategory,
  DocumentFilter,
  DocumentStatus,
  DocumentSummary,
  PagedResult,
  SiteDocument,
  UploadRules
} from './models'

/** HTTP only. No state, no UI logic. One method per endpoint. */
@Injectable({ providedIn: 'root' })
export class DocumentsApi {
  private readonly http = inject(HttpClient)
  private readonly base = '/api/documents'

  list(filter: DocumentFilter, pageSize: number): Observable<PagedResult<SiteDocument>> {
    let params = new HttpParams().set('page', filter.page).set('pageSize', pageSize)
    if (filter.category) params = params.set('category', filter.category)
    if (filter.status) params = params.set('status', filter.status)
    const search = filter.search.trim()
    if (search) params = params.set('search', search)
    return this.http.get<PagedResult<SiteDocument>>(this.base, { params })
  }

  summary(): Observable<DocumentSummary> {
    return this.http.get<DocumentSummary>(`${this.base}/summary`)
  }

  uploadRules(): Observable<UploadRules> {
    return this.http.get<UploadRules>(`${this.base}/upload-rules`)
  }

  /** observe: 'events' + reportProgress gives upload progress. */
  upload(file: File, category: DocumentCategory, title?: string): Observable<HttpEvent<SiteDocument>> {
    const body = new FormData()
    body.append('file', file)
    body.append('category', category)
    if (title) body.append('title', title)
    return this.http.post<SiteDocument>(this.base, body, { observe: 'events', reportProgress: true })
  }

  changeStatus(id: string, status: DocumentStatus): Observable<SiteDocument> {
    return this.http.patch<SiteDocument>(`${this.base}/${id}/status`, { status })
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`)
  }

  fileUrl(id: string): string {
    return `${this.base}/${id}/file`
  }
}
