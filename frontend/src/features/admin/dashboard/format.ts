export type GreetingKey = 'morning' | 'noon' | 'afternoon' | 'evening'

export function greetingKey(hour: number): GreetingKey {
  if (hour >= 5 && hour < 11) {
    return 'morning'
  }
  if (hour >= 11 && hour < 13) {
    return 'noon'
  }
  if (hour >= 13 && hour < 18) {
    return 'afternoon'
  }
  return 'evening'
}

/** Vietnamese names put the family name first: "Nguyễn Minh Anh" is greeted as "Minh Anh". */
export function greetingName(fullName: string): string {
  const parts = fullName.trim().split(/\s+/).filter(Boolean)
  if (parts.length >= 3) {
    return parts.slice(1).join(' ')
  }
  return parts[parts.length - 1] ?? ''
}

export function longDate(date: Date, language: string, timeZone?: string): string {
  const locale = language.startsWith('vi') ? 'vi-VN' : 'en-GB'
  const weekday = new Intl.DateTimeFormat(locale, { weekday: 'long', timeZone }).format(date)
  const day = new Intl.DateTimeFormat(locale, {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    timeZone,
  }).format(date)
  const label = weekday.charAt(0).toUpperCase() + weekday.slice(1)
  return `${label}, ${day}`
}

function dayKey(date: Date, timeZone?: string): string {
  return new Intl.DateTimeFormat('en-CA', {
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    timeZone,
  }).format(date)
}

/** "Today, 14:32", "Yesterday, 09:05" or "17/12/2026, 16:40". */
export function activityTime(
  value: string,
  timeZone: string | undefined,
  words: { today: string; yesterday: string },
  now: Date = new Date(),
): string {
  const at = new Date(value)
  const time = new Intl.DateTimeFormat('en-GB', {
    hour: '2-digit',
    minute: '2-digit',
    hour12: false,
    timeZone,
  }).format(at)
  const key = dayKey(at, timeZone)
  if (key === dayKey(now, timeZone)) {
    return `${words.today}, ${time}`
  }
  if (key === dayKey(new Date(now.getTime() - 24 * 60 * 60 * 1000), timeZone)) {
    return `${words.yesterday}, ${time}`
  }
  const date = new Intl.DateTimeFormat('en-GB', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    timeZone,
  }).format(at)
  return `${date}, ${time}`
}
