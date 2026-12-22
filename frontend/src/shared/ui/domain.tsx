import { useId, useRef, useState, type ClipboardEvent, type KeyboardEvent, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { savePreferences } from '../auth/preferences'
import { cn } from '../lib/cn'
import { Button, Checkbox, Progress, Select } from './controls'
import { IconChevronDown, IconCheck, IconCopy, IconLock, IconMoon, IconSun } from './icons'
import { ListSelect, type ListOption } from './listbox'
import { Tooltip } from './overlays'
import { useTheme } from '../theme/ThemeProvider'

export function OtpInput({
  value,
  onChange,
  onComplete,
  length = 6,
  invalid,
  disabled,
  label,
  autoFocus,
}: {
  value: string
  onChange: (v: string) => void
  onComplete?: (v: string) => void
  length?: number
  invalid?: boolean
  disabled?: boolean
  label: string
  autoFocus?: boolean
}) {
  const refs = useRef<Array<HTMLInputElement | null>>([])
  const chars = Array.from({ length }, (_, i) => value[i] ?? '')

  const commit = (next: string) => {
    const clean = next.replace(/\D/g, '').slice(0, length)
    onChange(clean)
    if (clean.length === length) onComplete?.(clean)
  }
  const focusAt = (i: number) => refs.current[Math.max(0, Math.min(length - 1, i))]?.focus()

  const onInput = (i: number, raw: string) => {
    const digits = raw.replace(/\D/g, '')
    if (!digits) return
    if (digits.length > 1) {
      commit(value.slice(0, i) + digits)
      focusAt(i + digits.length)
      return
    }
    const arr = chars.slice()
    arr[i] = digits
    commit(arr.join(''))
    focusAt(i + 1)
  }
  const onKeyDown = (i: number, e: KeyboardEvent<HTMLInputElement>) => {
    if (e.key === 'Backspace') {
      e.preventDefault()
      const arr = chars.slice()
      if (arr[i]) arr[i] = ''
      else if (i > 0) {
        arr[i - 1] = ''
        focusAt(i - 1)
      }
      onChange(arr.join('').replace(/\s/g, ''))
    } else if (e.key === 'ArrowLeft') focusAt(i - 1)
    else if (e.key === 'ArrowRight') focusAt(i + 1)
  }
  const onPaste = (e: ClipboardEvent<HTMLInputElement>) => {
    e.preventDefault()
    const text = e.clipboardData.getData('text')
    commit(text)
    focusAt(Math.min(length - 1, text.replace(/\D/g, '').length))
  }

  return (
    <div className="ui-otp" role="group" aria-label={label}>
      {chars.map((c, i) => (
        <input
          key={i}
          ref={(el) => {
            refs.current[i] = el
          }}
          className="ui-otp__cell"
          inputMode="numeric"
          autoComplete={i === 0 ? 'one-time-code' : 'off'}
          maxLength={length}
          value={c}
          disabled={disabled}
          aria-invalid={invalid || undefined}
          aria-label={`${label} ${i + 1}`}
          autoFocus={autoFocus && i === 0}
          onChange={(e) => onInput(i, e.target.value)}
          onKeyDown={(e) => onKeyDown(i, e)}
          onPaste={onPaste}
          onFocus={(e) => e.target.select()}
        />
      ))}
    </div>
  )
}

export function BulkBar({
  label,
  children,
  summary,
}: {
  label: string
  summary: ReactNode
  children: ReactNode
}) {
  return (
    <div className="ui-bulkbar" role="region" aria-label={label}>
      <span>{summary}</span>
      {children}
    </div>
  )
}

export function SaveBar({
  message,
  diff,
  meta,
  float = true,
  children,
}: {
  float?: boolean
  message: ReactNode
  diff?: ReactNode
  meta?: ReactNode
  children: ReactNode
}) {
  return (
    <div className={float ? 'ui-savebar ui-savebar--float' : 'ui-savebar'} role="region" aria-live="polite">
      <span className="ui-savebar__dot" />
      <span>
        {message}
        {diff}
        {meta ? <span className="ui-savebar__meta">{meta}</span> : null}
      </span>
      <div className="ui-toolbar ui-toolbar--tight ui-spacer">{children}</div>
    </div>
  )
}

export function RoleItem({
  to,
  mark,
  tint,
  name,
  sub,
  count,
  current,
  onSelect,
}: {
  to?: string
  mark: string
  tint: 1 | 2 | 3 | 4 | 5 | 6
  name: string
  sub: string
  count: number
  current?: boolean
  onSelect?: () => void
}) {
  return (
    <a
      href={to ?? '#'}
      className="ui-role"
      aria-current={current ? 'true' : undefined}
      onClick={(e) => {
        if (onSelect) {
          e.preventDefault()
          onSelect()
        }
      }}
    >
      <span className={cn('ui-role__mark', `ui-tint-${tint}`)}>{mark}</span>
      <span className="ui-role__text">
        <span className="ui-role__name">{name}</span>
        <span className="ui-role__sub">{sub}</span>
      </span>
      <span className="ui-badge">{count}</span>
    </a>
  )
}

export function PermGroup({
  name,
  tag,
  desc,
  countLabel,
  percent,
  open,
  onToggle,
  children,
}: {
  name: ReactNode
  tag?: ReactNode
  desc?: ReactNode
  countLabel: string
  percent: number
  open: boolean
  onToggle: () => void
  children?: ReactNode
}) {
  const [present, setPresent] = useState(open)
  if (open && !present) {
    setPresent(true)
  }
  return (
    <div className="ui-perm-group">
      <div className="ui-perm-group__head">
        <button
          type="button"
          className="ui-btn ui-btn--ghost ui-btn--icon ui-btn--sm"
          aria-expanded={open}
          onClick={onToggle}
          aria-label={typeof name === 'string' ? name : undefined}
        >
          <IconChevronDown />
        </button>
        <span className="ui-perm-group__title">
          <span className="ui-perm-group__name">
            {name}
            {tag ? <span className="ui-perm-group__tag">{tag}</span> : null}
          </span>
          {desc ? <span className="ui-perm-group__desc">{desc}</span> : null}
        </span>
        <span className="ui-perm-group__count">{countLabel}</span>
        <Progress percent={percent} />
      </div>
      {present ? (
        <div
          className="ui-perm-group__body"
          data-state={open ? 'open' : 'closed'}
          onAnimationEnd={(event) => {
            if (event.target === event.currentTarget && !open) {
              setPresent(false)
            }
          }}
        >
          <div>{children}</div>
        </div>
      ) : null}
    </div>
  )
}

export type ScopeOption = { value: string; label: string }

export function PermResource({
  name,
  checked,
  mixed,
  onToggleAll,
  countLabel,
  selectAllLabel,
  scope,
  readOnly,
  children,
}: {
  name: ReactNode
  readOnly?: boolean
  checked: boolean
  mixed: boolean
  onToggleAll: () => void
  countLabel: string
  selectAllLabel: string
  scope?: {
    label: string
    value: string
    options: ScopeOption[]
    onChange: (v: string) => void
    disabled?: boolean
    /** When set, the scope is a listbox so that blocked choices can say why. */
    listOptions?: ListOption[]
  }
  children: ReactNode
}) {
  const scopeLabelId = useId()
  return (
    <div className="ui-perm-res">
      <div className="ui-perm-res__head">
        <Checkbox
          mixed={mixed}
          checked={checked}
          disabled={readOnly}
          onChange={onToggleAll}
          aria-label={selectAllLabel}
        />
        {name}
        <span className="ui-badge">{countLabel}</span>
        {scope?.listOptions ? (
          <div className="ui-scope ui-spacer">
            <span id={scopeLabelId}>{scope.label}</span>
            <div className="ui-pop">
              <ListSelect
                small
                wide
                labelledBy={scopeLabelId}
                // Like a native select, an empty value reads as the first choice.
                value={scope.value || (scope.listOptions[0]?.value ?? '')}
                disabled={scope.disabled}
                options={scope.listOptions}
                onChange={scope.onChange}
              />
            </div>
          </div>
        ) : scope ? (
          <label className="ui-scope ui-spacer">
            {scope.label}
            <Select
              size_="sm"
              wrapClassName=""
              value={scope.value}
              disabled={scope.disabled}
              onChange={(e) => scope.onChange(e.target.value)}
            >
              {scope.options.map((o) => (
                <option key={o.value} value={o.value}>
                  {o.label}
                </option>
              ))}
            </Select>
          </label>
        ) : null}
      </div>
      <div className="ui-perm-grid ui-perm-grid--3">{children}</div>
    </div>
  )
}

export type PermDiff = 'added' | 'removed'

export function Perm({
  title,
  desc,
  badges,
  checked,
  diff,
  diffLabel,
  locked,
  beyond,
  readOnly,
  onChange,
  id,
}: {
  id?: string
  /** Set when the caller cannot give this permission; the text is the tooltip. */
  beyond?: string
  /** The whole role is view only for this caller. */
  readOnly?: boolean
  title: string
  desc?: string
  badges?: ReactNode
  checked: boolean
  diff?: PermDiff
  diffLabel?: string
  locked?: boolean
  onChange: (v: boolean) => void
}) {
  const blocked = !!beyond || !!readOnly
  const tipId = useId()
  const card = (
    <label
      id={id}
      className={cn(
        'ui-perm',
        checked && !diff && 'is-on',
        diff === 'added' && 'is-added',
        diff === 'removed' && 'is-removed',
        locked && !blocked && 'is-locked',
        beyond && 'is-beyond',
        readOnly && 'is-readonly',
      )}
    >
      <Checkbox
        checked={checked}
        disabled={locked && !blocked}
        aria-disabled={blocked || undefined}
        aria-describedby={beyond ? tipId : undefined}
        aria-label={title}
        onChange={(e) => {
          if (!blocked) {
            onChange(e.target.checked)
          }
        }}
      />
      <span className="ui-perm__text">
        <span className="ui-perm__title">
          {title}
          {badges}
          {beyond ? (
            <span className="ui-perm__lock" aria-hidden="true">
              <IconLock />
            </span>
          ) : null}
          {diff ? (
            <span
              className={cn(
                'ui-perm__diff',
                diff === 'added' ? 'ui-perm__diff--add' : 'ui-perm__diff--remove',
              )}
            >
              {diffLabel}
            </span>
          ) : null}
        </span>
        {desc ? <span className="ui-perm__desc">{desc}</span> : null}
        {beyond ? (
          <span id={tipId} className="ui-sr-only">
            {beyond}
          </span>
        ) : null}
      </span>
    </label>
  )
  return beyond ? <Tooltip label={beyond}>{card}</Tooltip> : card
}

export function DeviceItem({
  icon,
  title,
  sub,
  trailing,
}: {
  icon: ReactNode
  title: string
  sub: string
  trailing?: ReactNode
}) {
  return (
    <div className="ui-device">
      <span className="ui-device__icon">{icon}</span>
      <span className="ui-device__text">
        <span className="ui-device__title">{title}</span>
        <span className="ui-device__sub">{sub}</span>
      </span>
      {trailing ? <span className="ui-spacer">{trailing}</span> : null}
    </div>
  )
}

export function OptionMark({ pressed }: { pressed: boolean }) {
  return <span className="ui-option__mark">{pressed ? <IconCheck /> : null}</span>
}

export function Option({
  icon,
  title,
  sub,
  pressed,
  onClick,
}: {
  icon: ReactNode
  title: string
  sub?: string
  pressed: boolean
  onClick: () => void
}) {
  return (
    <button type="button" className="ui-option" aria-pressed={pressed} onClick={onClick}>
      <span className="ui-option__icon">{icon}</span>
      <span className="ui-option__text">
        <span className="ui-option__title">{title}</span>
        {sub ? <span className="ui-option__sub">{sub}</span> : null}
      </span>
      <OptionMark pressed={pressed} />
    </button>
  )
}

function ThumbPane({ dark }: { dark?: boolean }) {
  return (
    <span className={cn('ui-theme-thumb__pane', 'kt', dark && 'dark')}>
      <span className="ui-theme-thumb__win">
        <span className="ui-theme-thumb__side">
          <span className="ui-theme-thumb__logo" />
          <span className="ui-theme-thumb__line" />
        </span>
        <span className="ui-theme-thumb__body">
          <span className="ui-theme-thumb__title" />
          <span className="ui-theme-thumb__text" />
          <span className="ui-theme-thumb__btn" />
        </span>
      </span>
    </span>
  )
}

export function ThemeOptionCard({
  variant,
  label,
  pressed,
  onClick,
}: {
  variant: 'light' | 'dark' | 'system'
  label: string
  pressed: boolean
  onClick: () => void
}) {
  return (
    <button type="button" className="ui-option ui-option--card" aria-pressed={pressed} onClick={onClick}>
      <span className="ui-theme-thumb" aria-hidden="true">
        {variant === 'system' ? (
          <>
            <ThumbPane />
            <ThumbPane dark />
          </>
        ) : (
          <ThumbPane dark={variant === 'dark'} />
        )}
      </span>
      <span className="ui-option__foot">
        {label}
        <OptionMark pressed={pressed} />
      </span>
    </button>
  )
}

export function ErrorPage({
  icon,
  iconTone,
  code,
  title,
  text,
  actions,
  aside,
  meta,
  plain,
}: {
  icon: ReactNode
  iconTone?: 'danger' | 'warning'
  code?: string
  title: ReactNode
  text?: ReactNode
  actions?: ReactNode
  aside?: ReactNode
  meta?: ReactNode
  plain?: boolean
}) {
  return (
    <div className={cn('ui-error', plain && 'ui-error--plain')}>
      <span className={cn('ui-empty__icon', iconTone && `ui-empty__icon--${iconTone}`)}>{icon}</span>
      {code ? <span className="ui-error__code">{code}</span> : null}
      <h1 className="ui-error__title">{title}</h1>
      {text ? <p className="ui-error__text">{text}</p> : null}
      {aside ? <div className="ui-error__aside">{aside}</div> : null}
      {actions ? <div className="ui-error__actions">{actions}</div> : null}
      {meta}
    </div>
  )
}

export function IncidentCode({
  label,
  code,
  extra,
  copyLabel,
  copiedLabel,
}: {
  label: string
  code: string
  extra?: string
  copyLabel: string
  copiedLabel: string
}) {
  const copy = () => {
    void navigator.clipboard?.writeText(code)
  }
  return (
    <span className="ui-error__meta">
      {label} <code>{code}</code>
      {extra ? ` · ${extra}` : null}
      <Button variant="ghost" size="sm" icon aria-label={copyLabel} title={copiedLabel} onClick={copy}>
        <IconCopy />
      </Button>
    </span>
  )
}

export function ThemeToggleButton({ soft }: { label?: string; soft?: boolean }) {
  const { t } = useTranslation()
  const { resolved, setMode } = useTheme()
  const dark = resolved === 'dark'
  const flip = () => {
    const next = dark ? 'light' : 'dark'
    setMode(next)
    void savePreferences({ theme: next })
  }

  return (
    <Button
      variant={soft ? 'soft' : 'ghost'}
      icon
      className="ui-theme-toggle"
      aria-label={dark ? t('theme.toLight') : t('theme.toDark')}
      onClick={flip}
    >
      {dark ? <IconSun /> : <IconMoon />}
    </Button>
  )
}
