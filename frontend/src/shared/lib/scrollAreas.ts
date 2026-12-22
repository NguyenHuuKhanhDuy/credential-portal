/** The areas that scroll on their own; keep in step with the thin scrollbar rules in ui-kit.css. */
const AREAS =
  '.ui-page--split .ui-tpl__main, .ui-page--split .ui-tpl__aside, .ui-card__body--scroll, .ui-pick'
const LINGER_MS = 800

/** Marks an area with .is-scrolling while it scrolls, so its scrollbar shows. */
export function watchScrollAreas(): () => void {
  const timers = new Map<Element, number>()

  function onScroll(event: Event) {
    const area = event.target
    if (!(area instanceof Element) || !area.matches(AREAS)) {
      return
    }
    area.classList.add('is-scrolling')
    window.clearTimeout(timers.get(area))
    timers.set(
      area,
      window.setTimeout(() => {
        area.classList.remove('is-scrolling')
        timers.delete(area)
      }, LINGER_MS),
    )
  }

  // Scroll events do not bubble, so listen while they travel down.
  document.addEventListener('scroll', onScroll, { capture: true, passive: true })

  return () => {
    document.removeEventListener('scroll', onScroll, { capture: true })
    timers.forEach((timer, area) => {
      window.clearTimeout(timer)
      area.classList.remove('is-scrolling')
    })
    timers.clear()
  }
}
