import { DocumentSummary, PagedResult, SiteDocument } from '../core/models'

/** Shared test data (DRY across specs). */
export function makeDocument(overrides: Partial<SiteDocument> = {}): SiteDocument {
  return {
    id: 'doc-1',
    title: 'Level 01 Floor Plan',
    category: 'Architectural',
    status: 'Draft',
    allowedNextStatuses: ['InReview'],
    originalFileName: 'AR-B-01-01.pdf',
    contentType: 'application/pdf',
    sizeBytes: 2048,
    uploadedAtUtc: '2026-12-06T09:30:00Z',
    ...overrides
  }
}

export function makePage(items: SiteDocument[] = [makeDocument()]): PagedResult<SiteDocument> {
  return { items, total: items.length, page: 1, pageSize: 24 }
}

export const SUMMARY: DocumentSummary = {
  total: 3,
  totalBytes: 6144,
  byStatus: [
    { key: 'Draft', count: 1 },
    { key: 'InReview', count: 1 },
    { key: 'Reviewed', count: 1 },
    { key: 'Rejected', count: 0 }
  ],
  byCategory: [
    { key: 'Architectural', count: 2 },
    { key: 'Structural', count: 1 },
    { key: 'Mechanical', count: 0 },
    { key: 'Electrical', count: 0 },
    { key: 'Safety', count: 0 },
    { key: 'Other', count: 0 }
  ]
}

export const RULES = { maxBytes: 1024 * 1024, allowedExtensions: ['.pdf', '.png'] }
