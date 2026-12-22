import { useCallback, useState } from 'react'

/** Open/closed state of a nav group, remembered per user. Closed by default. */
export function useNavGroupOpen(
  userId: string | undefined,
  group: string,
): [boolean, (open: boolean) => void] {
  const key = `portal.nav.${userId ?? 'anon'}.${group}`
  const [open, setOpen] = useState(() => {
    try {
      return localStorage.getItem(key) === '1'
    } catch {
      return false
    }
  })

  const update = useCallback(
    (next: boolean) => {
      setOpen(next)
      try {
        localStorage.setItem(key, next ? '1' : '0')
      } catch {
        /* storage unavailable: ignore */
      }
    },
    [key],
  )

  return [open, update]
}
