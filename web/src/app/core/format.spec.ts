import { HttpErrorResponse } from '@angular/common/http'
import { describe, expect, it } from 'vitest'
import { errorMessage, extension, fileKind, formatBytes } from './format'

describe('formatBytes', () => {
  it.each([
    [0, '0 B'],
    [1023, '1023 B'],
    [1024, '1.0 KB'],
    [1536, '1.5 KB'],
    [25 * 1024 * 1024, '25.0 MB']
  ])('%i -> %s', (bytes, text) => expect(formatBytes(bytes)).toBe(text))
})

describe('file helpers', () => {
  it('reads the extension in lower case', () => expect(extension('Plan.PDF')).toBe('.pdf'))
  it('returns no extension for bare names', () => expect(extension('README')).toBe(''))
  it('maps extensions to thumbnail kinds', () => {
    expect(fileKind('a.pdf')).toBe('pdf')
    expect(fileKind('a.jpeg')).toBe('image')
    expect(fileKind('a.xlsx')).toBe('sheet')
    expect(fileKind('model.ifc')).toBe('model')
    expect(fileKind('notes.txt')).toBe('text')
  })
})

describe('errorMessage', () => {
  it('prefers the first field error from a ValidationProblemDetails', () => {
    const err = new HttpErrorResponse({ status: 400, error: { title: 'Bad', errors: { file: ['Too big.'] } } })
    expect(errorMessage(err)).toBe('Too big.')
  })

  it('falls back to ProblemDetails detail', () => {
    const err = new HttpErrorResponse({ status: 409, error: { title: 'Conflict', detail: 'Cannot move.' } })
    expect(errorMessage(err)).toBe('Cannot move.')
  })

  it('explains network failures', () => {
    expect(errorMessage(new HttpErrorResponse({ status: 0 }))).toContain('Cannot reach the server')
  })
})
