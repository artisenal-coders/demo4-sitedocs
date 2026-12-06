// Mirrors the C# contracts in src/SiteDocs.Application/Documents/DocumentContracts.cs.
export const CATEGORIES = ['Architectural', 'Structural', 'Mechanical', 'Electrical', 'Safety', 'Other'] as const
export const STATUSES = ['Draft', 'InReview', 'Reviewed', 'Rejected'] as const

export type DocumentCategory = (typeof CATEGORIES)[number]
export type DocumentStatus = (typeof STATUSES)[number]

export interface SiteDocument {
  id: string
  title: string
  category: DocumentCategory
  status: DocumentStatus
  /** From the server's domain model: the UI never re-implements the workflow. */
  allowedNextStatuses: DocumentStatus[]
  originalFileName: string
  contentType: string
  sizeBytes: number
  uploadedAtUtc: string
}

export interface PagedResult<T> {
  items: T[]
  total: number
  page: number
  pageSize: number
}

export interface CountItem<K> {
  key: K
  count: number
}

export interface DocumentSummary {
  total: number
  totalBytes: number
  byStatus: CountItem<DocumentStatus>[]
  byCategory: CountItem<DocumentCategory>[]
}

export interface UploadRules {
  maxBytes: number
  allowedExtensions: string[]
}

export interface DocumentFilter {
  category: DocumentCategory | null
  status: DocumentStatus | null
  search: string
  page: number
}

export type ViewMode = 'tile' | 'grid'

export const EMPTY_PAGE: PagedResult<SiteDocument> = { items: [], total: 0, page: 1, pageSize: 24 }
