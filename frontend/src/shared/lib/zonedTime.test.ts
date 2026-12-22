import { describe, expect, it } from 'vitest'
import { isoToZonedText, zonedTextToIso } from './zonedTime'

describe('zoned time', () => {
  it('reads wall-clock time in the company zone as UTC', () => {
    expect(zonedTextToIso('20/12/2026 · 22:00', 'Asia/Ho_Chi_Minh')).toBe('2026-12-20T15:00:00.000Z')
    expect(zonedTextToIso('1/1/2027 09:30', 'UTC')).toBe('2027-01-01T09:30:00.000Z')
  })

  it('rejects impossible or malformed values', () => {
    expect(zonedTextToIso('31/02/2026 · 22:00', 'UTC')).toBeNull()
    expect(zonedTextToIso('20/12/2026 · 25:00', 'UTC')).toBeNull()
    expect(zonedTextToIso('tomorrow', 'UTC')).toBeNull()
  })

  it('formats back to the same text', () => {
    expect(isoToZonedText('2026-12-20T15:00:00.000Z', 'Asia/Ho_Chi_Minh')).toBe('20/12/2026 · 22:00')
  })
})
