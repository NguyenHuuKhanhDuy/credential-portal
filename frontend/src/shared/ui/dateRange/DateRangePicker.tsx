import { Popover as RPopover } from 'radix-ui'
import { useId, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { cn } from '../../lib/cn'
import { Button } from '../controls'
import { IconCalendar, IconChevronDown, IconChevronRight } from '../icons'
import { Calendar } from './Calendar'
import {
  MAX_RANGE_DAYS,
  PRESETS,
  addDays,
  addMonths,
  formatDay,
  formatRange,
  monthStart,
  parseDay,
  presetOf,
  presetRange,
  spanDays,
  type Day,
  type DayRange,
} from './dates'
import { useNarrow } from './useNarrow'

type Props = {
  value: DayRange
  today: Day
  onApply: (range: DayRange) => void
  disabled?: boolean
}

/** A button naming the current range, opening presets, two typed dates and a calendar. */
export function DateRangePicker({ value, today, onApply, disabled }: Props) {
  const { t, i18n } = useTranslation('dateRange')
  const [open, setOpen] = useState(false)
  const preset = presetOf(value, today)
  const text = preset ? t(`presets.${preset}`) : formatRange(value, i18n.language)

  return (
    <RPopover.Root open={open} onOpenChange={setOpen}>
      <RPopover.Trigger asChild>
        <button
          type="button"
          className="ui-input ui-select ui-select--fit"
          aria-haspopup="dialog"
          aria-label={t('trigger', { value: text })}
          disabled={disabled}
        >
          <IconCalendar />
          <span className="ui-select__value">{text}</span>
          <IconChevronDown />
        </button>
      </RPopover.Trigger>
      <RPopover.Portal>
        <RPopover.Content
          className="ui-daterange ui-daterange--portal"
          align="end"
          sideOffset={6}
          collisionPadding={12}
          aria-label={t('dialog')}
        >
          <RangePanel
            value={value}
            today={today}
            onCancel={() => setOpen(false)}
            onApply={(range) => {
              setOpen(false)
              onApply(range)
            }}
          />
        </RPopover.Content>
      </RPopover.Portal>
    </RPopover.Root>
  )
}

/** Holds the draft; it is dropped whenever the popover closes without applying. */
function RangePanel({
  value,
  today,
  onApply,
  onCancel,
}: {
  value: DayRange
  today: Day
  onApply: (range: DayRange) => void
  onCancel: () => void
}) {
  const { t, i18n } = useTranslation('dateRange')
  const language = i18n.language
  const narrow = useNarrow()
  const months = narrow ? 1 : 2
  const min = addDays(today, -MAX_RANGE_DAYS)
  const [start, setStart] = useState<Day | undefined>(value.from)
  const [end, setEnd] = useState<Day | undefined>(value.to)
  const [custom, setCustom] = useState(presetOf(value, today) === null)
  // The month on the right is the one the range ends in.
  const [rightMonth, setRightMonth] = useState(monthStart(value.to))
  const view = addMonths(rightMonth, 1 - months)
  const [fromText, setFromText] = useState(formatDay(value.from, language))
  const [toText, setToText] = useState(formatDay(value.to, language))
  const [fromError, setFromError] = useState<string>()
  const [toError, setToError] = useState<string>()

  const select = (from: Day | undefined, to: Day | undefined) => {
    setStart(from)
    setEnd(to)
    setCustom(true)
    setFromText(from ? formatDay(from, language) : '')
    setToText(to ? formatDay(to, language) : '')
    setFromError(undefined)
    setToError(undefined)
  }

  const pick = (day: Day) => {
    if (!start || end || day < start) {
      select(day, undefined)
    } else {
      select(start, day)
    }
  }

  const showMonth = (day: Day) => {
    const month = monthStart(day)
    if (month < view || month > rightMonth) {
      setRightMonth(month)
    }
  }

  const problem = (day: Day | null) => {
    if (!day) {
      return t('invalidDate')
    }
    return day < min || day > today ? t('outOfRange') : undefined
  }

  const typeFrom = (text: string) => {
    setFromText(text)
    setCustom(true)
    const day = parseDay(text, language)
    const error = problem(day)
    setFromError(text.length >= 10 ? error : undefined)
    if (day && !error) {
      setStart(day)
      showMonth(day)
      if (end && (end < day || spanDays(day, end) > MAX_RANGE_DAYS)) {
        setEnd(undefined)
        setToText('')
      }
    } else {
      setStart(undefined)
    }
  }

  const typeTo = (text: string) => {
    setToText(text)
    setCustom(true)
    const day = parseDay(text, language)
    let error = problem(day)
    if (!error && day && start && day < start) {
      error = t('endBeforeStart')
    }
    if (!error && day && start && spanDays(start, day) > MAX_RANGE_DAYS) {
      error = t('tooLong', { count: MAX_RANGE_DAYS })
    }
    setToError(text.length >= 10 ? error : undefined)
    if (day && !error) {
      setEnd(day)
      showMonth(day)
    } else {
      setEnd(undefined)
    }
  }

  const complete = !!start && !!end
  const pressed = custom || !complete ? null : presetOf({ from: start, to: end }, today)

  return (
    <>
      <div className="ui-daterange__presets" role="group" aria-label={t('presetsLabel')}>
        {PRESETS.map((id) => (
          <button
            key={id}
            type="button"
            className="ui-daterange__preset"
            aria-pressed={pressed === id}
            onClick={() => onApply(presetRange(id, today))}
          >
            {t(`presets.${id}`)}
          </button>
        ))}
        <button
          type="button"
          className="ui-daterange__preset"
          aria-pressed={pressed === null}
          onClick={() => setCustom(true)}
        >
          {t('presets.custom')}
        </button>
      </div>
      <div className="ui-daterange__body">
        <div className="ui-daterange__main">
          <div className="ui-daterange__inputs">
            <DateInput
              label={t('from')}
              value={fromText}
              error={fromError}
              onChange={typeFrom}
              onBlur={() => setFromError(fromText ? problem(parseDay(fromText, language)) : undefined)}
            />
            <span className="ui-daterange__arrow" aria-hidden="true">
              <IconChevronRight />
            </span>
            <DateInput
              label={t('to')}
              value={toText}
              error={toError}
              onChange={typeTo}
              onBlur={() => {
                if (toText && !toError) {
                  setToError(problem(parseDay(toText, language)))
                }
              }}
            />
          </div>
          <Calendar
            view={view}
            months={months}
            onView={(next) => setRightMonth(addMonths(next, months - 1))}
            start={start}
            end={end}
            today={today}
            min={min}
            max={today}
            maxEnd={start ? addDays(start, MAX_RANGE_DAYS - 1) : undefined}
            onPick={pick}
          />
        </div>
        <div className="ui-daterange__foot">
          <span className="ui-daterange__info">
            <span className="ui-daterange__sum">
              {complete ? (
                <>
                  <strong>{t('days', { count: spanDays(start, end) })}</strong> ·{' '}
                  {formatRange({ from: start, to: end }, language)}
                </>
              ) : (
                t(start ? 'pickEnd' : 'pickStart')
              )}
            </span>
            <span className="ui-meta">{t('maxDays', { count: MAX_RANGE_DAYS })}</span>
          </span>
          <span className="ui-daterange__actions">
            <Button variant="ghost" size="sm" onClick={onCancel}>
              {t('cancel')}
            </Button>
            <Button
              variant="primary"
              size="sm"
              disabled={!complete || !!fromError || !!toError}
              onClick={() => complete && onApply({ from: start, to: end })}
            >
              {t('apply')}
            </Button>
          </span>
        </div>
      </div>
    </>
  )
}

export function DateInput({
  label,
  value,
  error,
  invalid,
  mono,
  placeholder,
  onChange,
  onBlur,
}: {
  label: string
  value: string
  error?: string
  invalid?: boolean
  mono?: boolean
  placeholder?: string
  onChange: (value: string) => void
  onBlur?: () => void
}) {
  const { t } = useTranslation('dateRange')
  const id = useId()
  return (
    <label className="ui-field">
      <span className="ui-label">{label}</span>
      <input
        className={cn('ui-input ui-input--sm', mono && 'ui-mono')}
        value={value}
        placeholder={placeholder ?? t('placeholder')}
        inputMode="numeric"
        aria-invalid={error || invalid ? true : undefined}
        aria-describedby={error ? id : undefined}
        onChange={(event) => onChange(event.target.value)}
        onBlur={onBlur}
      />
      {error ? (
        <span id={id} className="ui-help ui-help--error">
          {error}
        </span>
      ) : null}
    </label>
  )
}
