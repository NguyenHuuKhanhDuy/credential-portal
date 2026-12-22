import { Popover as RPopover } from 'radix-ui'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { isoToZonedText, zonedTextToIso } from '@/shared/lib/zonedTime'
import { Button, Input } from '@/shared/ui/controls'
import { Calendar } from '@/shared/ui/dateRange/Calendar'
import { useNarrow } from '@/shared/ui/dateRange/useNarrow'
import { addMonths, formatDay, monthStart, parseDay, todayIn, type Day } from '@/shared/ui/dateRange/dates'
import { ListSelect } from '@/shared/ui/listbox'
import { fullStamp } from './common'

export type Expiry = { preset: string } | { at: string }

const HOUR = 3_600_000
const PRESETS = [
  { id: 'h1', hours: 1 },
  { id: 'h24', hours: 24 },
  { id: 'd3', hours: 72 },
  { id: 'd7', hours: 168 },
  { id: 'd14', hours: 336 },
  { id: 'd30', hours: 720 },
]

export function presetForDays(days: number): Expiry {
  return { preset: days === 1 ? 'h24' : `d${days}` }
}

/** The moment the choice stands for, counted from now. */
export function expiryInstant(expiry: Expiry, now = Date.now()): string {
  if ('at' in expiry) {
    return expiry.at
  }
  const hours = PRESETS.find((p) => p.id === expiry.preset)?.hours ?? 168
  return new Date(now + hours * HOUR).toISOString()
}

function utcOffset(instant: string, timeZone: string): string {
  const name = new Intl.DateTimeFormat('en-US', { timeZone, timeZoneName: 'shortOffset' })
    .formatToParts(new Date(instant))
    .find((p) => p.type === 'timeZoneName')?.value
  return (name ?? 'GMT').replace('GMT', 'UTC')
}

export function ExpiryPicker({
  id,
  labelledBy,
  value,
  onChange,
  maxDays,
  timeZone,
  short,
}: {
  id?: string
  labelledBy: string
  value: Expiry
  onChange: (value: Expiry) => void
  maxDays: number
  timeZone: string
  /** In a narrow place a preset is named without its end time, which the list still shows. */
  short?: boolean
}) {
  const { t } = useTranslation('credentials')
  const [custom, setCustom] = useState(false)
  // The times shown beside the presets count from when the form opened; the real one counts from saving.
  const [now] = useState(() => Date.now())

  const presets = PRESETS.filter((p) => p.hours <= maxDays * 24)
  const options = presets.map((p) => ({
    value: p.id,
    title: t(`expiry.presets.${p.id}`),
    sub: t('expiry.until', { time: fullStamp(expiryInstant({ preset: p.id }, now), timeZone) }),
  }))
  options.push({ value: 'custom', title: t('expiry.custom'), sub: '' })

  const time = fullStamp(expiryInstant(value, now), timeZone)
  const full = () => {
    if ('at' in value) {
      return time
    }
    const name = t(`expiry.presets.${value.preset}`)
    return short ? name : t('expiry.value', { name, time })
  }
  const display = full()

  return (
    <RPopover.Root open={custom} onOpenChange={setCustom}>
      <RPopover.Anchor>
        <ListSelect
          id={id}
          labelledBy={labelledBy}
          value={'at' in value ? 'custom' : value.preset}
          display={display}
          options={options.map((o) => ({ ...o, sub: o.sub || undefined }))}
          onChange={(next) => {
            if (next === 'custom') {
              // The list closes first; opening at once would be taken as a click outside the panel.
              window.setTimeout(() => setCustom(true))
            } else {
              onChange({ preset: next })
            }
          }}
        />
      </RPopover.Anchor>
      <RPopover.Portal>
        <RPopover.Content
          className="ui-daterange ui-daterange--single ui-daterange--portal"
          align="end"
          sideOffset={6}
          collisionPadding={12}
          aria-label={t('expiry.dialog')}
          onCloseAutoFocus={(event) => event.preventDefault()}
        >
          <CustomPanel
            initial={expiryInstant(value)}
            maxDays={maxDays}
            timeZone={timeZone}
            onCancel={() => setCustom(false)}
            onApply={(at) => {
              setCustom(false)
              onChange({ at })
            }}
          />
        </RPopover.Content>
      </RPopover.Portal>
    </RPopover.Root>
  )
}

/** "2026-12-29" and "11:55" of an instant, on the company's clock. */
function splitZoned(instant: string, timeZone: string): { day: Day; time: string } {
  const [date = '', time = ''] = isoToZonedText(instant, timeZone).split(' · ')
  const [d, m, y] = date.split('/')
  return { day: `${y}-${m}-${d}` as Day, time }
}

const slashed = (day: Day) => day.split('-').reverse().join('/')

function CustomPanel({
  initial,
  maxDays,
  timeZone,
  onApply,
  onCancel,
}: {
  initial: string
  maxDays: number
  timeZone: string
  onApply: (instant: string) => void
  onCancel: () => void
}) {
  const { t, i18n } = useTranslation('credentials')
  const language = i18n.language
  const months = useNarrow() ? 1 : 2
  const today = todayIn(timeZone)
  const [first] = useState(() => splitZoned(initial, timeZone))
  const [now] = useState(() => Date.now())
  const limit = new Date(now + maxDays * 24 * HOUR).toISOString()
  const lastDay = splitZoned(limit, timeZone).day

  const [day, setDay] = useState<Day>(first.day)
  const [dayText, setDayText] = useState(formatDay(first.day, language))
  const [time, setTime] = useState(first.time)
  const [view, setView] = useState(monthStart(first.day))

  const typed = parseDay(dayText, language)
  const match = /^([01]?\d|2[0-3]):([0-5]\d)$/.exec(time.trim())
  const normal = match ? `${match[1]!.padStart(2, '0')}:${match[2]}` : null
  const instant = typed && normal ? zonedTextToIso(`${slashed(typed)} ${normal}`, timeZone) : null
  const error = !typed
    ? t('expiry.invalidDate')
    : !instant
      ? t('expiry.invalidTime')
      : Date.parse(instant) <= now
        ? t('expiry.past')
        : Date.parse(instant) > Date.parse(limit)
          ? t('expiry.tooFar')
          : undefined

  const left = () => {
    const minutes = Math.floor((Date.parse(instant!) - now) / 60_000)
    return [
      minutes >= 1440 ? t('expiry.day', { count: Math.floor(minutes / 1440) }) : '',
      minutes % 1440 >= 60 ? t('expiry.hours', { count: Math.floor((minutes % 1440) / 60) }) : '',
      minutes < 1440 && minutes % 60 ? t('expiry.minute', { count: minutes % 60 }) : '',
    ]
      .filter(Boolean)
      .join(' ')
  }

  const showMonth = (next: Day) => {
    const month = monthStart(next)
    if (month < view || month > addMonths(view, months - 1)) {
      setView(month)
    }
  }

  return (
    <div className="ui-daterange__body">
      <div className="ui-daterange__main">
        <div className="ui-daterange__inputs ui-daterange__inputs--time">
          <label className="ui-field">
            <span className="ui-label">{t('expiry.date')}</span>
            <Input
              size_="sm"
              inputMode="numeric"
              value={dayText}
              invalid={!typed}
              onChange={(e) => {
                setDayText(e.target.value)
                const next = parseDay(e.target.value, language)
                if (next) {
                  setDay(next)
                  showMonth(next)
                }
              }}
            />
          </label>
          <label className="ui-field">
            <span className="ui-label">{t('expiry.hour')}</span>
            <Input
              size_="sm"
              className="ui-mono"
              inputMode="numeric"
              placeholder="hh:mm"
              value={time}
              invalid={!normal}
              onChange={(e) => setTime(e.target.value)}
            />
          </label>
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
          start={day}
          end={day}
          today={today}
          min={today}
          max={lastDay}
          onPick={(next) => {
            setDay(next)
            setDayText(formatDay(next, language))
          }}
        />
      </div>
      <div className="ui-daterange__foot">
        <span className="ui-daterange__sum">
          {instant && !error ? (
            <>
              <strong>{t('expiry.left', { duration: left() })}</strong> ·{' '}
            </>
          ) : null}
          {t('expiry.max', { time: fullStamp(limit, timeZone) })}
        </span>
        <span className="ui-meta">{t('expiry.zone', { offset: utcOffset(instant ?? limit, timeZone) })}</span>
        <span className="ui-spacer" />
        <Button variant="ghost" size="sm" onClick={onCancel}>
          {t('pick.cancel')}
        </Button>
        <Button
          variant="primary"
          size="sm"
          disabled={!!error || !instant}
          onClick={() => instant && onApply(instant)}
        >
          {t('list.apply')}
        </Button>
      </div>
    </div>
  )
}
