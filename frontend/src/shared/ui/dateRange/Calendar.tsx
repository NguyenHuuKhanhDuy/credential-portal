import { useEffect, useRef, useState, type KeyboardEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { cn } from '../../lib/cn'
import { Button } from '../controls'
import { IconChevronLeft, IconChevronRight } from '../icons'
import { addDays, addMonths, dayParts, makeDay, monthStart, weekday, type Day } from './dates'

export type CalendarProps = {
  /** First day of the leftmost month on screen. */
  view: Day
  months: 1 | 2
  onView: (view: Day) => void
  start?: Day
  end?: Day
  today: Day
  min?: Day
  max?: Day
  /** While only the start is chosen, days after this one would make the range too long. */
  maxEnd?: Day
  onPick: (day: Day) => void
}

const DOW = {
  vi: ['T2', 'T3', 'T4', 'T5', 'T6', 'T7', 'CN'],
  en: ['Mo', 'Tu', 'We', 'Th', 'Fr', 'Sa', 'Su'],
}

function monthTitle(month: Day, language: string): string {
  const { year, month: number } = dayParts(month)
  if (language.startsWith('vi')) {
    return `Tháng ${number}, ${year}`
  }
  return new Intl.DateTimeFormat('en-GB', { month: 'long', year: 'numeric', timeZone: 'UTC' }).format(
    new Date(month),
  )
}

function dayLabel(day: Day, language: string): string {
  const { year, month, date } = dayParts(day)
  if (language.startsWith('vi')) {
    return `${date} tháng ${month} ${year}`
  }
  return new Intl.DateTimeFormat('en-GB', { dateStyle: 'long', timeZone: 'UTC' }).format(new Date(day))
}

export function Calendar({
  view,
  months,
  onView,
  start,
  end,
  today,
  min,
  max,
  maxEnd,
  onPick,
}: CalendarProps) {
  const { t, i18n } = useTranslation('dateRange')
  const language = i18n.language
  const [hover, setHover] = useState<Day>()
  const [focus, setFocus] = useState<Day>()
  const moveFocus = useRef(false)
  const root = useRef<HTMLDivElement>(null)

  const shown = Array.from({ length: months }, (_, i) => addMonths(view, i))
  const after = addMonths(view, months)
  const isShown = (day?: Day) => !!day && day >= view && day < after
  const isDisabled = (day: Day) =>
    (!!min && day < min) || (!!max && day > max) || (!!maxEnd && !!start && !end && day > maxEnd)

  // One day of the grid is reachable with Tab; the arrows move from there.
  const firstFree = min && min > view ? min : view
  const tabDay = [focus, start, today].find((day) => isShown(day) && !isDisabled(day!)) ?? firstFree
  const previewEnd = start && !end && hover && hover > start && !isDisabled(hover) ? hover : undefined

  useEffect(() => {
    if (moveFocus.current && focus) {
      moveFocus.current = false
      root.current?.querySelector<HTMLButtonElement>(`[data-day="${focus}"]`)?.focus()
    }
  }, [focus, view])

  const onKeyDown = (event: KeyboardEvent, day: Day) => {
    const moves: Record<string, () => Day> = {
      ArrowLeft: () => addDays(day, -1),
      ArrowRight: () => addDays(day, 1),
      ArrowUp: () => addDays(day, -7),
      ArrowDown: () => addDays(day, 7),
      PageUp: () => addMonths(day, -1),
      PageDown: () => addMonths(day, 1),
    }
    const move = moves[event.key]
    if (!move) {
      return
    }
    event.preventDefault()
    let next = move()
    if (min && next < min) {
      next = min
    }
    if (max && next > max) {
      next = max
    }
    if (isDisabled(next)) {
      return
    }
    moveFocus.current = true
    setFocus(next)
    setHover(next)
    if (next < view) {
      onView(monthStart(next))
    } else if (next >= after) {
      onView(addMonths(monthStart(next), 1 - months))
    }
  }

  const dayClass = (day: Day) => {
    const isStart = day === start
    const hasRange = !!start && !!end && end > start
    return cn(
      'ui-cal__day',
      day === today && 'is-today',
      isStart && 'is-start',
      isStart && hasRange && 'has-range',
      isStart && !!previewEnd && 'has-preview',
      hasRange && day === end && 'is-end',
      !!start && !!end && day > start && day < end && 'is-in-range',
      !!start && !!previewEnd && day > start && day < previewEnd && 'is-preview',
      day === previewEnd && 'is-preview-end',
    )
  }

  const prevDisabled = !!min && view <= monthStart(min)
  const nextDisabled = !!max && addMonths(view, months - 1) >= monthStart(max)

  return (
    <div className="ui-daterange__months" ref={root} onMouseLeave={() => setHover(undefined)}>
      {shown.map((month, index) => {
        const { year, month: number } = dayParts(month)
        const length = dayParts(makeDay(year, number + 1, 0)).date
        const title = monthTitle(month, language)
        return (
          <div key={month} className="ui-cal">
            <div className="ui-cal__head">
              {index === 0 ? (
                <Button
                  variant="ghost"
                  size="sm"
                  icon
                  aria-label={t('prevMonth')}
                  disabled={prevDisabled}
                  onClick={() => onView(addMonths(view, -1))}
                >
                  <IconChevronLeft />
                </Button>
              ) : (
                <span className="ui-cal__navgap" />
              )}
              <span className="ui-cal__title">{title}</span>
              {index === months - 1 ? (
                <Button
                  variant="ghost"
                  size="sm"
                  icon
                  aria-label={t('nextMonth')}
                  disabled={nextDisabled}
                  onClick={() => onView(addMonths(view, 1))}
                >
                  <IconChevronRight />
                </Button>
              ) : (
                <span className="ui-cal__navgap" />
              )}
            </div>
            <div className="ui-cal__grid" role="group" aria-label={title}>
              {DOW[language.startsWith('vi') ? 'vi' : 'en'].map((name) => (
                <span key={name} className="ui-cal__dow" aria-hidden="true">
                  {name}
                </span>
              ))}
              {Array.from({ length: weekday(month) }, (_, i) => (
                <span key={`blank-${i}`} className="ui-cal__blank" />
              ))}
              {Array.from({ length }, (_, i) => {
                const day = addDays(month, i)
                return (
                  <button
                    key={day}
                    type="button"
                    className={dayClass(day)}
                    data-day={day}
                    tabIndex={day === tabDay ? 0 : -1}
                    disabled={isDisabled(day)}
                    aria-label={dayLabel(day, language)}
                    aria-pressed={day === start || day === end ? true : undefined}
                    aria-current={day === today ? 'date' : undefined}
                    onClick={() => onPick(day)}
                    onMouseEnter={() => setHover(day)}
                    onFocus={() => setFocus(day)}
                    onKeyDown={(event) => onKeyDown(event, day)}
                  >
                    <span>{i + 1}</span>
                  </button>
                )
              })}
            </div>
          </div>
        )
      })}
    </div>
  )
}
