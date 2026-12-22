import { zonedTextToIso } from '@/shared/lib/zonedTime'

/** A calendar day as "YYYY-MM-DD"; it has no time zone of its own, and sorts as text. */
export type Day = string
export type DayRange = { from: Day; to: Day }
export type PresetId = 'today' | 'yesterday' | 'last7' | 'last30' | 'thisMonth' | 'lastMonth'

export const PRESETS: PresetId[] = ['today', 'yesterday', 'last7', 'last30', 'thisMonth', 'lastMonth']
export const MAX_RANGE_DAYS = 365

const two = (value: number) => String(value).padStart(2, '0')

export function dayParts(day: Day) {
  const [year = 0, month = 1, date = 1] = day.split('-').map(Number)
  return { year, month, date }
}

/** Builds a day; months and dates outside their range roll over, like Date does. */
export function makeDay(year: number, month: number, date: number): Day {
  const value = new Date(Date.UTC(year, month - 1, date))
  return `${value.getUTCFullYear()}-${two(value.getUTCMonth() + 1)}-${two(value.getUTCDate())}`
}

export function addDays(day: Day, amount: number): Day {
  const { year, month, date } = dayParts(day)
  return makeDay(year, month, date + amount)
}

export function monthStart(day: Day): Day {
  return `${day.slice(0, 7)}-01`
}

export function addMonths(day: Day, amount: number): Day {
  const { year, month, date } = dayParts(day)
  const length = dayParts(makeDay(year, month + amount + 1, 0)).date
  return makeDay(year, month + amount, Math.min(date, length))
}

/** How many days the range covers, both ends included. */
export function spanDays(from: Day, to: Day): number {
  return Math.round((Date.parse(to) - Date.parse(from)) / 86_400_000) + 1
}

/** 0 for Monday through 6 for Sunday. */
export function weekday(day: Day): number {
  return (new Date(day).getUTCDay() + 6) % 7
}

export function todayIn(timeZone: string | undefined, now: Date = new Date()): Day {
  return new Intl.DateTimeFormat('en-CA', {
    timeZone,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).format(now)
}

const isVi = (language: string) => language.startsWith('vi')

export function formatShort(day: Day, language: string): string {
  const { month, date } = dayParts(day)
  return isVi(language) ? `${two(date)}/${two(month)}` : `${two(month)}/${two(date)}`
}

export function formatDay(day: Day, language: string): string {
  return `${formatShort(day, language)}/${dayParts(day).year}`
}

/** "12/12 – 22/12/2026"; the first year is only repeated when the two differ. */
export function formatRange({ from, to }: DayRange, language: string): string {
  if (from === to) {
    return formatDay(from, language)
  }
  const sameYear = dayParts(from).year === dayParts(to).year
  const first = sameYear ? formatShort(from, language) : formatDay(from, language)
  return `${first} – ${formatDay(to, language)}`
}

/** Reads dd/mm/yyyy (vi) or mm/dd/yyyy (en); null when it is not a real date. */
export function parseDay(text: string, language: string): Day | null {
  const match = /^\s*(\d{1,2})\/(\d{1,2})\/(\d{4})\s*$/.exec(text)
  if (!match) {
    return null
  }
  const [first = 0, second = 0, year = 0] = match.slice(1).map(Number)
  const date = isVi(language) ? first : second
  const month = isVi(language) ? second : first
  const day = makeDay(year, month, date)
  const parts = dayParts(day)
  return parts.year === year && parts.month === month && parts.date === date ? day : null
}

export function presetRange(id: PresetId, today: Day): DayRange {
  const { year, month } = dayParts(today)
  switch (id) {
    case 'today':
      return { from: today, to: today }
    case 'yesterday':
      return { from: addDays(today, -1), to: addDays(today, -1) }
    case 'last7':
      return { from: addDays(today, -6), to: today }
    case 'last30':
      return { from: addDays(today, -29), to: today }
    case 'thisMonth':
      return { from: monthStart(today), to: today }
    case 'lastMonth':
      return { from: makeDay(year, month - 1, 1), to: makeDay(year, month, 0) }
  }
}

export function presetOf(range: DayRange, today: Day): PresetId | null {
  const found = PRESETS.find((id) => {
    const preset = presetRange(id, today)
    return preset.from === range.from && preset.to === range.to
  })
  return found ?? null
}

/** The UTC instant at which the day begins in the zone. */
export function startOfDayIso(day: Day, timeZone: string): string | undefined {
  const { year, month, date } = dayParts(day)
  return zonedTextToIso(`${two(date)}/${two(month)}/${year} 00:00`, timeZone) ?? undefined
}
