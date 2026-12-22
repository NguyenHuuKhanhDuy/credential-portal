type Parts = { year: number; month: number; day: number; hour: number; minute: number }

function partsIn(timeZone: string, ms: number): Parts {
  const formatter = new Intl.DateTimeFormat('en-US', {
    timeZone,
    hourCycle: 'h23',
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
  })
  const result: Record<string, number> = {}
  for (const part of formatter.formatToParts(new Date(ms))) {
    if (part.type !== 'literal') {
      result[part.type] = Number(part.value)
    }
  }
  return {
    year: result.year ?? 0,
    month: result.month ?? 1,
    day: result.day ?? 1,
    hour: result.hour ?? 0,
    minute: result.minute ?? 0,
  }
}

function offsetMinutes(timeZone: string, ms: number): number {
  const base = Math.floor(ms / 60_000) * 60_000
  const p = partsIn(timeZone, base)
  const asUtc = Date.UTC(p.year, p.month - 1, p.day, p.hour, p.minute)
  return Math.round((asUtc - base) / 60_000)
}

const PATTERN = /^\s*(\d{1,2})\/(\d{1,2})\/(\d{4})\s*(?:[·,-]\s*)?(\d{1,2}):(\d{2})\s*$/

/** Reads "20/12/2026 · 22:00" as wall-clock time in the given zone and returns the UTC instant as ISO text, or null when invalid. */
export function zonedTextToIso(text: string, timeZone: string): string | null {
  const match = PATTERN.exec(text)
  if (!match) {
    return null
  }
  const [day = 0, month = 0, year = 0, hour = 0, minute = 0] = match.slice(1).map(Number)
  if (month < 1 || month > 12 || day < 1 || day > 31 || hour > 23 || minute > 59) {
    return null
  }
  const wall = Date.UTC(year, month - 1, day, hour, minute)
  const check = new Date(wall)
  if (check.getUTCMonth() !== month - 1 || check.getUTCDate() !== day) {
    return null
  }
  let ms = wall - offsetMinutes(timeZone, wall) * 60_000
  ms = wall - offsetMinutes(timeZone, ms) * 60_000
  return new Date(ms).toISOString()
}

/** Formats a UTC instant as "20/12/2026 · 22:00" in the given zone. */
export function isoToZonedText(iso: string, timeZone: string): string {
  const p = partsIn(timeZone, new Date(iso).getTime())
  const two = (value: number) => String(value).padStart(2, '0')
  return `${two(p.day)}/${two(p.month)}/${p.year} · ${two(p.hour)}:${two(p.minute)}`
}
