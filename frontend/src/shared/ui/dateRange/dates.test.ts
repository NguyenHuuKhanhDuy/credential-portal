import { describe, expect, it } from 'vitest'
import {
  addMonths,
  formatRange,
  parseDay,
  presetOf,
  presetRange,
  spanDays,
  startOfDayIso,
  todayIn,
  weekday,
} from './dates'

describe('date range days', () => {
  it('reads and writes dates in the order of the language', () => {
    expect(parseDay('12/03/2026', 'vi')).toBe('2026-03-12')
    expect(parseDay('12/03/2026', 'en')).toBe('2026-12-03')
    expect(parseDay('31/02/2026', 'vi')).toBeNull()
    expect(parseDay('1/2', 'vi')).toBeNull()
    expect(formatRange({ from: '2026-12-12', to: '2026-12-22' }, 'vi')).toBe('12/12 – 22/12/2026')
    expect(formatRange({ from: '2025-12-30', to: '2026-01-02' }, 'en')).toBe('12/30/2025 – 01/02/2026')
  })

  it('knows the preset ranges', () => {
    expect(presetRange('last7', '2026-12-22')).toEqual({ from: '2026-12-16', to: '2026-12-22' })
    expect(presetRange('lastMonth', '2026-01-05')).toEqual({ from: '2025-12-01', to: '2025-12-31' })
    expect(presetOf({ from: '2026-12-01', to: '2026-12-22' }, '2026-12-22')).toBe('thisMonth')
    expect(presetOf({ from: '2026-12-12', to: '2026-12-22' }, '2026-12-22')).toBeNull()
  })

  it('counts days with both ends and starts weeks on Monday', () => {
    expect(spanDays('2026-12-12', '2026-12-22')).toBe(11)
    expect(weekday('2026-12-21')).toBe(0)
    expect(weekday('2026-12-20')).toBe(6)
    expect(addMonths('2026-01-31', 1)).toBe('2026-02-28')
  })

  it('turns a day into the instant it begins in a zone', () => {
    expect(startOfDayIso('2026-12-22', 'Asia/Ho_Chi_Minh')).toBe('2026-12-21T17:00:00.000Z')
    expect(todayIn('Asia/Ho_Chi_Minh', new Date('2026-12-21T18:00:00Z'))).toBe('2026-12-22')
  })
})
