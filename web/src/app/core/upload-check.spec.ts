import { describe, expect, it } from 'vitest'
import { checkFile } from './upload-check'

const rules = { maxBytes: 10, allowedExtensions: ['.pdf', '.png'] }
const file = (name: string, size: number) => new File([new Uint8Array(size)], name)

describe('checkFile', () => {
  it('accepts an allowed file within the limit', () => expect(checkFile(file('a.pdf', 5), rules)).toBeNull())
  it('rejects empty files', () => expect(checkFile(file('a.pdf', 0), rules)).toBe('File is empty.'))
  it('rejects files over the limit', () => expect(checkFile(file('a.pdf', 11), rules)).toContain('Larger than'))
  it('rejects types the server does not allow', () => expect(checkFile(file('a.exe', 5), rules)).toContain('not allowed'))
  it('defers to the server until rules load', () => expect(checkFile(file('a.exe', 5), null)).toBeNull())
})
