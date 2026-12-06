import { provideHttpClient } from '@angular/common/http'
import { provideHttpClientTesting } from '@angular/common/http/testing'
import { TestBed } from '@angular/core/testing'
import { beforeEach, describe, expect, it } from 'vitest'
import { makeDocument } from '../testing/fixtures'
import { DocumentTiles } from './document-tiles'

describe('DocumentTiles', () => {
  beforeEach(() => TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] }))

  it('renders title, status label and only the status moves the server allows', () => {
    const fixture = TestBed.createComponent(DocumentTiles)
    fixture.componentRef.setInput('documents', [
      makeDocument({ status: 'InReview', allowedNextStatuses: ['Reviewed', 'Rejected'] })
    ])
    fixture.detectChanges()
    const el: HTMLElement = fixture.nativeElement

    expect(el.querySelector('.tile-title')?.textContent).toContain('Level 01 Floor Plan')
    expect(el.querySelector('.pill')?.textContent).toBe('In review')
    const options = Array.from(el.querySelectorAll('option')).map((o) => o.textContent?.trim())
    expect(options).toEqual(['Change status…', 'Mark reviewed', 'Reject'])
    expect(el.querySelector('a')?.getAttribute('href')).toBe('/api/documents/doc-1/file')
  })

  it('hides the status menu when the workflow is finished', () => {
    const fixture = TestBed.createComponent(DocumentTiles)
    fixture.componentRef.setInput('documents', [makeDocument({ status: 'Reviewed', allowedNextStatuses: [] })])
    fixture.detectChanges()

    expect(fixture.nativeElement.querySelector('select')).toBeNull()
  })
})
