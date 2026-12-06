import { extension, formatBytes } from './format'
import { UploadRules } from './models'

/**
 * Fast feedback before upload, using the rules the server publishes.
 * UX only: the server re-checks everything (including file signatures).
 */
export function checkFile(file: File, rules: UploadRules | null): string | null {
  if (!rules) return null
  if (file.size === 0) return 'File is empty.'
  if (file.size > rules.maxBytes) return `Larger than ${formatBytes(rules.maxBytes)}.`
  const ext = extension(file.name)
  if (!rules.allowedExtensions.includes(ext)) return `${ext || 'This file type'} is not allowed.`
  return null
}
