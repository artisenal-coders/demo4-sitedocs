import { HttpErrorResponse } from '@angular/common/http'
import { DocumentStatus } from './models'

const UNITS = ['B', 'KB', 'MB', 'GB'] as const

export function formatBytes(bytes: number): string {
  let value = bytes
  let unit = 0
  while (value >= 1024 && unit < UNITS.length - 1) {
    value /= 1024
    unit++
  }
  return `${value.toFixed(unit === 0 ? 0 : 1)} ${UNITS[unit]}`
}

export const STATUS_LABEL: Record<DocumentStatus, string> = {
  Draft: 'Draft',
  InReview: 'In review',
  Reviewed: 'Reviewed',
  Rejected: 'Rejected'
}

/** Verb for the action that moves a document INTO this status. */
export const STATUS_ACTION: Record<DocumentStatus, string> = {
  Draft: 'Return to draft',
  InReview: 'Submit for review',
  Reviewed: 'Mark reviewed',
  Rejected: 'Reject'
}

export type FileKind = 'pdf' | 'image' | 'sheet' | 'model' | 'text'

export function fileKind(fileName: string): FileKind {
  const ext = extension(fileName)
  if (ext === '.pdf') return 'pdf'
  if (['.png', '.jpg', '.jpeg'].includes(ext)) return 'image'
  if (['.xlsx', '.csv'].includes(ext)) return 'sheet'
  if (ext === '.ifc') return 'model'
  return 'text'
}

export function extension(fileName: string): string {
  const dot = fileName.lastIndexOf('.')
  return dot < 0 ? '' : fileName.slice(dot).toLowerCase()
}

/** ASP.NET ProblemDetails / ValidationProblemDetails → one readable sentence. */
export function errorMessage(err: unknown): string {
  if (!(err instanceof HttpErrorResponse)) return 'Something went wrong. Try again.'
  if (err.status === 0) return 'Cannot reach the server. Check your connection.'
  const body = err.error as { title?: string; detail?: string; errors?: Record<string, string[]> } | null
  const fieldErrors = body?.errors ? Object.values(body.errors).flat() : []
  return fieldErrors[0] ?? body?.detail ?? body?.title ?? `Request failed (${err.status}).`
}
