import { useQuery } from '@tanstack/react-query'
import { getSystemStatus } from '@/shared/api/generated/endpoints/system/system'

export function useSystemStatus() {
  return useQuery({
    queryKey: ['system-status'],
    staleTime: 60_000,
    refetchInterval: 5 * 60_000,
    queryFn: async () => (await getSystemStatus()).data.data,
  })
}

/** "22:00–23:00 thứ Bảy, 20/12" (vi) or "22:00–23:00 Sat, 12/20" (en), in the viewer's time zone. */
export function formatMaintenanceWindow(startsAt: string, endsAt: string, language: string): string {
  const start = new Date(startsAt)
  const end = new Date(endsAt)
  const time = new Intl.DateTimeFormat(language, { hour: '2-digit', minute: '2-digit', hour12: false })
  const weekday = new Intl.DateTimeFormat(language, {
    weekday: language.startsWith('vi') ? 'long' : 'short',
  }).format(start)
  const dateParts = new Intl.DateTimeFormat(language, { day: '2-digit', month: '2-digit' }).formatToParts(
    start,
  )
  const day2 = dateParts.find((part) => part.type === 'day')?.value ?? ''
  const month2 = dateParts.find((part) => part.type === 'month')?.value ?? ''
  const date = language.startsWith('vi') ? `${day2}/${month2}` : `${month2}/${day2}`
  const dayName = language.startsWith('vi') ? weekday.charAt(0).toLowerCase() + weekday.slice(1) : weekday
  return `${time.format(start)}–${time.format(end)} ${dayName}, ${date}`
}
