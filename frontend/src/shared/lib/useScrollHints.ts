import { useCallback, useEffect, useState } from 'react'

interface ScrollHints {
  scrolled: boolean
  hasMore: boolean
  hiddenAlerts: number
}

const NONE: ScrollHints = { scrolled: false, hasMore: false, hiddenAlerts: 0 }

/**
 * Tracks a scrollable dialog body: whether it has left the top (is-scrolled), whether content remains below
 * (has-more) and how many alerts are still hidden below the fold. Updates on scroll, resize and content changes.
 */
export function useScrollHints() {
  const [element, setElement] = useState<HTMLDivElement | null>(null)
  const [hints, setHints] = useState<ScrollHints>(NONE)

  useEffect(() => {
    if (!element) {
      return
    }
    const update = () => {
      const scrolled = element.scrollTop > 0
      const hasMore = element.scrollTop + element.clientHeight < element.scrollHeight - 1
      let hiddenAlerts = 0
      if (hasMore) {
        const bottom = element.getBoundingClientRect().bottom
        for (const alert of element.querySelectorAll('.ui-alert')) {
          if (alert.getBoundingClientRect().bottom > bottom + 1) {
            hiddenAlerts += 1
          }
        }
      }
      setHints((previous) => {
        if (
          previous.scrolled === scrolled &&
          previous.hasMore === hasMore &&
          previous.hiddenAlerts === hiddenAlerts
        ) {
          return previous
        }
        return { scrolled, hasMore, hiddenAlerts }
      })
    }

    const resize = new ResizeObserver(update)
    const watchChildren = () => {
      resize.disconnect()
      resize.observe(element)
      for (const child of element.children) {
        resize.observe(child)
      }
    }
    const mutation = new MutationObserver(() => {
      watchChildren()
      update()
    })

    watchChildren()
    mutation.observe(element, { childList: true, subtree: true })
    element.addEventListener('scroll', update, { passive: true })
    const frame = requestAnimationFrame(update)

    return () => {
      cancelAnimationFrame(frame)
      element.removeEventListener('scroll', update)
      resize.disconnect()
      mutation.disconnect()
    }
  }, [element])

  const scrollToAlert = useCallback(() => {
    if (!element) {
      return
    }
    const bottom = element.getBoundingClientRect().bottom
    for (const alert of element.querySelectorAll('.ui-alert')) {
      if (alert.getBoundingClientRect().bottom > bottom + 1) {
        alert.scrollIntoView({ block: 'nearest', behavior: 'smooth' })
        return
      }
    }
  }, [element])

  return [setElement, hints, scrollToAlert] as const
}
