import type { TFunction } from 'i18next'
import { ApiError } from '@/shared/api/errors'
import { queryClient } from '@/shared/auth/authStore'
import i18n, { formatDate } from '@/shared/i18n'
import { Badge } from '@/shared/ui/controls'
import type { useToast } from '@/shared/ui/feedback'

export type Kind = 'requests' | 'shares'

/** Every query of the module starts with this path, so one call refreshes lists, details and counts. */
export function refreshCredentials() {
  return queryClient.invalidateQueries({
    predicate: (q) => typeof q.queryKey[0] === 'string' && q.queryKey[0].startsWith('/api/credentials'),
  })
}

const TONES: Record<
  string,
  { tone?: 'primary' | 'success' | 'warning' | 'danger' | 'outline'; dot: boolean }
> = {
  waiting: { tone: 'primary', dot: true },
  opened: { tone: 'warning', dot: true },
  received: { tone: 'success', dot: true },
  unviewed: { tone: 'primary', dot: true },
  partial: { tone: 'warning', dot: true },
  usedUp: { dot: false },
  expired: { dot: false },
  revoked: { tone: 'outline', dot: false },
  locked: { tone: 'danger', dot: true },
}

export function StatusBadge({ status, kind, t }: { status: string; kind: Kind; t: TFunction }) {
  const look = TONES[status] ?? { dot: false }
  const key = status === 'expired' && kind === 'shares' ? 'expiredDeleted' : status
  return (
    <Badge tone={look.tone} dot={look.dot}>
      {t(`status.${key}`)}
    </Badge>
  )
}

export const isLive = (status: string) =>
  ['waiting', 'opened', 'unviewed', 'partial', 'locked'].includes(status)

function parts(value: Date | string, timeZone: string | undefined) {
  const list = new Intl.DateTimeFormat('en-GB', {
    timeZone,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
    hour12: false,
  }).formatToParts(new Date(value))
  const of = (type: string) => list.find((p) => p.type === type)?.value ?? ''
  return { day: `${of('day')}/${of('month')}`, year: of('year'), time: `${of('hour')}:${of('minute')}` }
}

/** "23/12 · 18:00" */
export function dayAndTime(value: string, timeZone?: string): string {
  const p = parts(value, timeZone)
  return `${p.day} · ${p.time}`
}

/** "23/12 18:00" */
export function shortStamp(value: string, timeZone?: string): string {
  const p = parts(value, timeZone)
  return `${p.day} ${p.time}`
}

export function clockTime(value: string, timeZone?: string): string {
  return parts(value, timeZone).time
}

/** "Hôm nay 10:42", "hôm qua 16:20" or "20/12 09:10". */
export function relativeStamp(value: string, t: TFunction, timeZone?: string, capital = false): string {
  const day = formatDate(value, timeZone)
  const time = clockTime(value, timeZone)
  if (day === formatDate(new Date(), timeZone)) {
    return t(capital ? 'time.todayUp' : 'time.today', { time })
  }
  if (day === formatDate(new Date(Date.now() - 86_400_000), timeZone)) {
    return t(capital ? 'time.yesterdayUp' : 'time.yesterday', { time })
  }
  return shortStamp(value, timeZone)
}

export function closedText(closedAt: string, t: TFunction, timeZone?: string): string {
  if (formatDate(closedAt, timeZone) === formatDate(new Date(), timeZone)) {
    return t('time.closedToday', { time: clockTime(closedAt, timeZone) })
  }
  return t('time.closedOn', { date: parts(closedAt, timeZone).day })
}

export const fullDate = (value: string, timeZone?: string) => formatDate(value, timeZone)
/** "29/12/2026 11:55", the same order in both languages. */
export function fullStamp(value: string, timeZone?: string): string {
  const p = parts(value, timeZone)
  return `${p.day}/${p.year} ${p.time}`
}

export function errorText(error: unknown): string | undefined {
  return error instanceof ApiError ? error.message : undefined
}

type Toast = ReturnType<typeof useToast>

export async function copyText(value: string, toast: Toast, t: TFunction, done?: string): Promise<boolean> {
  try {
    await navigator.clipboard.writeText(value)
    toast.show({ tone: 'success', title: done ?? t('actions.copied') })
    return true
  } catch {
    toast.show({ tone: 'danger', title: t('actions.copyFailed') })
    return false
  }
}

export function fileSizeText(bytes: number): string {
  const [size, unit] = bytes >= 1024 * 1024 ? [bytes / 1024 / 1024, 'MB'] : [bytes / 1024, 'KB']
  // "4,2 KB" in Vietnamese, as the design writes it.
  return `${size.toLocaleString(i18n.language, { maximumFractionDigits: 1 })} ${unit}`
}
