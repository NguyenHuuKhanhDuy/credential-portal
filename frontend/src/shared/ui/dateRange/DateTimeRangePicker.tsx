import { Popover as RPopover } from 'radix-ui'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { zonedTextToIso } from '@/shared/lib/zonedTime'
import { Button } from '../controls'
import { IconCalendar, IconChevronDown, IconChevronRight } from '../icons'
import { Calendar } from './Calendar'
import { DateInput } from './DateRangePicker'
import { addMonths, dayParts, formatDay, formatShort, monthStart, parseDay, type Day } from './dates'
import { useNarrow } from './useNarrow'

/** Wall-clock times in the company zone, with the time written as "22:00". */
export type Schedule = { startDay: Day; startTime: string; endDay: Day; endTime: string }

type Props = {
  value: Schedule | null
  today: Day
  timeZone: string
  onApply: (schedule: Schedule) => void
  disabled?: boolean
}

const TIME = /^\s*([01]?\d|2[0-3]):([0-5]\d)\s*$/

function normalTime(text: string): string | null {
  const match = TIME.exec(text)
  return match ? `${match[1]!.padStart(2, '0')}:${match[2]}` : null
}

export function toInstant(day: Day, time: string, timeZone: string): string | null {
  const { year, month, date } = dayParts(day)
  return zonedTextToIso(`${date}/${month}/${year} ${time}`, timeZone)
}

function weekdayName(day: Day, language: string): string {
  return new Intl.DateTimeFormat(language.startsWith('vi') ? 'vi-VN' : 'en-GB', {
    weekday: 'long',
    timeZone: 'UTC',
  }).format(new Date(day))
}

/** "Thứ Bảy 20/12/2026, 22:00 – 23:00", or both days when the window crosses midnight. */
function describe(value: Schedule, language: string, withYear: boolean): string {
  const day = (d: Day) =>
    `${weekdayName(d, language)} ${withYear ? formatDay(d, language) : formatShort(d, language)}`
  if (value.startDay === value.endDay) {
    return `${day(value.startDay)}, ${value.startTime} – ${value.endTime}`
  }
  return `${day(value.startDay)}, ${value.startTime} – ${day(value.endDay)}, ${value.endTime}`
}

function utcOffset(instant: string, timeZone: string): string {
  const part = new Intl.DateTimeFormat('en-US', { timeZone, timeZoneName: 'shortOffset' })
    .formatToParts(new Date(instant))
    .find((p) => p.type === 'timeZoneName')
  return (part?.value ?? 'UTC').replace('GMT', 'UTC')
}

export function DateTimeRangePicker({ value, today, timeZone, onApply, disabled }: Props) {
  const { t, i18n } = useTranslation('dateRange')
  const [open, setOpen] = useState(false)
  const text = value ? describe(value, i18n.language, true) : t('schedule.empty')

  return (
    <RPopover.Root open={open} onOpenChange={setOpen}>
      <RPopover.Trigger asChild>
        <button
          type="button"
          className="ui-input ui-select"
          aria-haspopup="dialog"
          aria-label={`${t('schedule.label')}: ${text}`}
          disabled={disabled}
        >
          <IconCalendar />
          <span className={value ? 'ui-select__value' : 'ui-select__value is-placeholder'}>
            {value ? text : t('schedule.placeholder')}
          </span>
          <IconChevronDown />
        </button>
      </RPopover.Trigger>
      <RPopover.Portal>
        <RPopover.Content
          className="ui-daterange ui-daterange--single ui-daterange--portal"
          align="start"
          sideOffset={6}
          collisionPadding={12}
          aria-label={t('schedule.dialog')}
        >
          <SchedulePanel
            value={value}
            today={today}
            timeZone={timeZone}
            onCancel={() => setOpen(false)}
            onApply={(schedule) => {
              setOpen(false)
              onApply(schedule)
            }}
          />
        </RPopover.Content>
      </RPopover.Portal>
    </RPopover.Root>
  )
}

function SchedulePanel({
  value,
  today,
  timeZone,
  onApply,
  onCancel,
}: {
  value: Schedule | null
  today: Day
  timeZone: string
  onApply: (schedule: Schedule) => void
  onCancel: () => void
}) {
  const { t, i18n } = useTranslation('dateRange')
  const language = i18n.language
  const months = useNarrow() ? 1 : 2
  const [start, setStart] = useState<Day | undefined>(value?.startDay)
  // Left out while the second day has not been clicked; the window is then within the start day.
  const [end, setEnd] = useState<Day | undefined>(value?.endDay)
  const [view, setView] = useState(monthStart(value?.startDay ?? today))
  const [startText, setStartText] = useState(value ? formatDay(value.startDay, language) : '')
  const [endText, setEndText] = useState(value ? formatDay(value.endDay, language) : '')
  const [startTime, setStartTime] = useState(value?.startTime ?? '22:00')
  const [endTime, setEndTime] = useState(value?.endTime ?? '23:00')

  const pick = (day: Day) => {
    if (!start || end || day < start) {
      setStart(day)
      setEnd(undefined)
      setStartText(formatDay(day, language))
      setEndText(formatDay(day, language))
    } else {
      setEnd(day)
      setEndText(formatDay(day, language))
    }
  }

  const showMonth = (day: Day) => {
    const month = monthStart(day)
    if (month < view || month > addMonths(view, months - 1)) {
      setView(month)
    }
  }

  const startDay = parseDay(startText, language)
  const endDay = parseDay(endText, language)
  const from = normalTime(startTime)
  const to = normalTime(endTime)

  // The day already saved stays acceptable, so a running window can still be edited.
  const isPast = (day: Day | null, saved?: Day) => !!day && day < today && day !== saved
  const dateError = (text: string, day: Day | null, saved?: Day) => {
    if (!text) {
      return undefined
    }
    if (!day) {
      return t('invalidDate')
    }
    return isPast(day, saved) ? t('schedule.pastDate') : undefined
  }
  const startDateError = dateError(startText, startDay, value?.startDay)
  const endDateError = dateError(endText, endDay, value?.endDay)

  const startsAt = startDay && from ? toInstant(startDay, from, timeZone) : null
  const endsAt = endDay && to ? toInstant(endDay, to, timeZone) : null
  const backwards = !!startsAt && !!endsAt && endsAt <= startsAt
  const error =
    startDateError ??
    endDateError ??
    (!from || !to ? t('schedule.invalidTime') : undefined) ??
    (backwards ? t('schedule.endAfterStart', { time: from }) : undefined)
  const complete = !!startDay && !!endDay && !!from && !!to && !error

  const duration = () => {
    const minutes = Math.round((Date.parse(endsAt!) - Date.parse(startsAt!)) / 60_000)
    return [
      minutes >= 1440 ? t('schedule.day', { count: Math.floor(minutes / 1440) }) : '',
      minutes % 1440 >= 60 ? t('schedule.hour', { count: Math.floor((minutes % 1440) / 60) }) : '',
      minutes % 60 ? t('schedule.minute', { count: minutes % 60 }) : '',
    ]
      .filter(Boolean)
      .join(' ')
  }

  return (
    <div className="ui-daterange__body">
      <div className="ui-daterange__main">
        <div className="ui-daterange__inputs ui-daterange__inputs--time">
          <DateInput
            label={t('schedule.start')}
            value={startText}
            invalid={!!startDateError}
            onChange={(text) => {
              setStartText(text)
              const day = parseDay(text, language)
              if (day) {
                setStart(day)
                showMonth(day)
              }
            }}
          />
          <DateInput
            label={t('schedule.time')}
            mono
            placeholder="hh:mm"
            value={startTime}
            invalid={!from}
            onChange={setStartTime}
          />
          <span className="ui-daterange__arrow" aria-hidden="true">
            <IconChevronRight />
          </span>
          <DateInput
            label={t('schedule.end')}
            value={endText}
            invalid={!!endDateError}
            onChange={(text) => {
              setEndText(text)
              const day = parseDay(text, language)
              if (day) {
                setEnd(day)
                showMonth(day)
              }
            }}
          />
          <DateInput
            label={t('schedule.time')}
            mono
            placeholder="hh:mm"
            value={endTime}
            invalid={!to || backwards}
            onChange={setEndTime}
          />
        </div>
        {error ? (
          <span className="ui-help ui-help--error" role="alert">
            {error}
          </span>
        ) : null}
        <Calendar
          view={view}
          months={months}
          onView={setView}
          start={start}
          end={end}
          today={today}
          min={today}
          onPick={pick}
        />
      </div>
      <div className="ui-daterange__foot">
        <span className="ui-daterange__info">
          {complete ? (
            <span className="ui-daterange__sum">
              <strong>{t('schedule.lasts', { duration: duration() })}</strong> ·{' '}
              {describe({ startDay, startTime: from, endDay, endTime: to }, language, false)}
            </span>
          ) : (
            <span className="ui-daterange__sum ui-status-text--danger">{t('schedule.invalid')}</span>
          )}
          <span className="ui-meta">
            {t('schedule.zone', { offset: utcOffset(startsAt ?? new Date().toISOString(), timeZone) })}
          </span>
        </span>
        <span className="ui-daterange__actions">
          <Button variant="ghost" size="sm" onClick={onCancel}>
            {t('cancel')}
          </Button>
          <Button
            variant="primary"
            size="sm"
            disabled={!complete}
            onClick={() => complete && onApply({ startDay, startTime: from, endDay, endTime: to })}
          >
            {t('apply')}
          </Button>
        </span>
      </div>
    </div>
  )
}
