import { useEffect, useId, useRef, useState, type ReactNode } from 'react'
import { IconArrowDown, IconArrowUp } from '@/shared/ui/icons'

export type SettingsSection = { title: string; content: ReactNode }

/** Height of a jump button with its fade; a section is scrolled to just below it. */
const JUMP_ROOM = 48

/**
 * The right column of a create page: one card split into named sections. When the column is still taller
 * than the screen, a button at its top or bottom edge jumps to the first or the last section.
 */
export function SettingsColumn({ title, sections }: { title: string; sections: SettingsSection[] }) {
  const id = useId()
  const column = useRef<HTMLElement>(null)
  const first = useRef<HTMLHeadingElement>(null)
  const last = useRef<HTMLHeadingElement>(null)
  const [hidden, setHidden] = useState({ first: false, last: false })

  useEffect(() => {
    const observer = new IntersectionObserver(
      (entries) => {
        for (const entry of entries) {
          const which = entry.target === first.current ? 'first' : 'last'
          const gone = entry.intersectionRatio < 0.9
          setHidden((current) => (current[which] === gone ? current : { ...current, [which]: gone }))
        }
      },
      { root: column.current, threshold: [0, 0.9, 1] },
    )
    for (const heading of [first.current, last.current]) {
      if (heading) {
        observer.observe(heading)
      }
    }
    return () => observer.disconnect()
  }, [])

  const jump = (heading: HTMLElement | null) => {
    const box = column.current
    if (!box || !heading) {
      return
    }
    const offset = heading.getBoundingClientRect().top - box.getBoundingClientRect().top
    const calm = window.matchMedia('(prefers-reduced-motion: reduce)').matches
    // The button goes away once its section shows, so the focus moves to the column first.
    box.focus({ preventScroll: true })
    box.scrollTo({
      top: heading === first.current ? 0 : box.scrollTop + offset - JUMP_ROOM,
      behavior: calm ? 'auto' : 'smooth',
    })
  }

  const firstTitle = sections[0]?.title
  const lastTitle = sections[sections.length - 1]?.title

  return (
    <aside ref={column} className="ui-tpl__aside" tabIndex={0} aria-label={title}>
      {hidden.first ? (
        <div className="ui-aside-jump ui-aside-jump--up">
          <button
            type="button"
            className="ui-btn ui-btn--secondary ui-btn--sm ui-btn--pill"
            onClick={() => jump(first.current)}
          >
            <IconArrowUp />
            {firstTitle}
          </button>
        </div>
      ) : null}
      <div className="ui-card">
        <div className="ui-card__header">
          <div>
            <h2 className="ui-card__title">{title}</h2>
          </div>
        </div>
        <div className="ui-card__body">
          {sections.map((section, i) => (
            <section key={section.title} className="ui-card__section" aria-labelledby={`${id}-${i}`}>
              <h3
                id={`${id}-${i}`}
                ref={i === 0 ? first : i === sections.length - 1 ? last : undefined}
                className="ui-card__section-title"
              >
                {section.title}
              </h3>
              <div className="ui-stack ui-stack--sm">{section.content}</div>
            </section>
          ))}
        </div>
      </div>
      {hidden.last ? (
        <div className="ui-aside-jump ui-aside-jump--down">
          <button
            type="button"
            className="ui-btn ui-btn--secondary ui-btn--sm ui-btn--pill"
            onClick={() => jump(last.current)}
          >
            <IconArrowDown />
            {lastTitle}
          </button>
        </div>
      ) : null}
    </aside>
  )
}
