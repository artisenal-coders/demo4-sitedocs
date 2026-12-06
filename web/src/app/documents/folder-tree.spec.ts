import { TestBed } from '@angular/core/testing'
import { describe, expect, it } from 'vitest'
import { SUMMARY } from '../testing/fixtures'
import { FolderTree } from './folder-tree'

describe('FolderTree', () => {
  const render = () => {
    const fixture = TestBed.createComponent(FolderTree)
    fixture.componentRef.setInput('summary', SUMMARY)
    fixture.componentRef.setInput('selected', 'Structural')
    fixture.detectChanges()
    return fixture
  }

  it('shows every folder with its count and marks the current one', () => {
    const el: HTMLElement = render().nativeElement
    const items = Array.from(el.querySelectorAll('button'))

    expect(items).toHaveLength(7) // All folders + 6 categories
    expect(items[0].textContent).toContain('3')
    const current = el.querySelector('[aria-current="true"]')
    expect(current?.textContent).toContain('Structural')
  })

  it('emits the clicked folder', () => {
    const fixture = render()
    let picked: string | null | undefined
    fixture.componentInstance.select.subscribe((c) => (picked = c))

    const buttons: HTMLButtonElement[] = Array.from(fixture.nativeElement.querySelectorAll('button'))
    buttons.find((b) => b.textContent?.includes('Architectural'))!.click()

    expect(picked).toBe('Architectural')
  })
})
