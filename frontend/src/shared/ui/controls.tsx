import {
  forwardRef,
  useId,
  useState,
  type ButtonHTMLAttributes,
  type InputHTMLAttributes,
  type ReactNode,
  type SelectHTMLAttributes,
  type TextareaHTMLAttributes,
} from 'react'
import { cn } from '../lib/cn'
import { IconChevronDown, IconEye, IconEyeOff } from './icons'

export type ButtonProps = ButtonHTMLAttributes<HTMLButtonElement> & {
  variant?: 'primary' | 'secondary' | 'ghost' | 'danger' | 'soft'
  size?: 'sm' | 'md' | 'lg'
  icon?: boolean
  link?: boolean
  pill?: boolean
  block?: boolean
  loading?: boolean
}

export const Button = forwardRef<HTMLButtonElement, ButtonProps>(function Button(
  {
    variant = 'secondary',
    size = 'md',
    icon,
    link,
    pill,
    block,
    loading,
    className,
    children,
    disabled,
    type = 'button',
    onClick,
    ...rest
  },
  ref,
) {
  return (
    <button
      ref={ref}
      type={type}
      disabled={disabled || loading}
      aria-busy={loading || undefined}
      className={cn(
        'ui-btn',
        `ui-btn--${variant}`,
        size !== 'md' && `ui-btn--${size}`,
        icon && 'ui-btn--icon',
        link && 'ui-btn--link',
        pill && 'ui-btn--pill',
        block && 'ui-btn--block',
        className,
      )}
      {...rest}
      // A blocked button stays focusable so its reason can be read, and does nothing.
      onClick={rest['aria-disabled'] ? undefined : onClick}
    >
      {loading ? <span className="ui-spinner" aria-hidden="true" /> : null}
      {children}
    </button>
  )
})

type FieldProps = {
  label?: ReactNode
  required?: boolean
  help?: ReactNode
  error?: ReactNode
  children: (ids: { id: string; describedBy: string | undefined; invalid: boolean }) => ReactNode
  className?: string
}

export function Field({ label, required, help, error, children, className }: FieldProps) {
  const id = useId()
  const helpId = `${id}-help`
  const hasText = Boolean(error || help)
  return (
    <div className={cn('ui-field', className)}>
      {label ? (
        <label className="ui-label" htmlFor={id}>
          {label}
          {required ? (
            <span className="ui-label__req" aria-hidden="true">
              *
            </span>
          ) : null}
        </label>
      ) : null}
      {children({ id, describedBy: hasText ? helpId : undefined, invalid: Boolean(error) })}
      {error ? (
        <span id={helpId} className="ui-help ui-help--error" role="alert">
          {error}
        </span>
      ) : help ? (
        <span id={helpId} className="ui-help">
          {help}
        </span>
      ) : null}
    </div>
  )
}

export type InputProps = InputHTMLAttributes<HTMLInputElement> & {
  size_?: 'sm' | 'lg'
  soft?: boolean
  invalid?: boolean
}

export const Input = forwardRef<HTMLInputElement, InputProps>(function Input(
  { size_, soft, invalid, className, ...rest },
  ref,
) {
  return (
    <input
      ref={ref}
      aria-invalid={invalid || undefined}
      className={cn('ui-input', size_ && `ui-input--${size_}`, soft && 'ui-input--soft', className)}
      {...rest}
    />
  )
})

export const Textarea = forwardRef<
  HTMLTextAreaElement,
  TextareaHTMLAttributes<HTMLTextAreaElement> & { invalid?: boolean }
>(function Textarea({ invalid, className, ...rest }, ref) {
  return (
    <textarea ref={ref} aria-invalid={invalid || undefined} className={cn('ui-input', className)} {...rest} />
  )
})

export const Select = forwardRef<
  HTMLSelectElement,
  SelectHTMLAttributes<HTMLSelectElement> & { size_?: 'sm' | 'lg'; invalid?: boolean; wrapClassName?: string }
>(function Select({ size_, invalid, wrapClassName, className, children, ...rest }, ref) {
  return (
    <span className={cn('ui-input-wrap ui-input-wrap--select', wrapClassName)}>
      <select
        ref={ref}
        aria-invalid={invalid || undefined}
        className={cn('ui-input', size_ && `ui-input--${size_}`, className)}
        {...rest}
      >
        {children}
      </select>
      <IconChevronDown />
    </span>
  )
})

export function InputWithIcon({
  icon,
  className,
  wrapClassName,
  ...rest
}: InputProps & { icon: ReactNode; wrapClassName?: string }) {
  return (
    <span className={cn('ui-input-wrap', wrapClassName)}>
      {icon}
      <Input className={className} {...rest} />
    </span>
  )
}

export type CheckboxProps = Omit<InputHTMLAttributes<HTMLInputElement>, 'type'> & { mixed?: boolean }

export const Checkbox = forwardRef<HTMLInputElement, CheckboxProps>(function Checkbox(
  { mixed, className, ...rest },
  ref,
) {
  return (
    <input
      ref={(el) => {
        if (el) el.indeterminate = Boolean(mixed)
        if (typeof ref === 'function') ref(el)
        else if (ref) ref.current = el
      }}
      type="checkbox"
      aria-checked={mixed ? 'mixed' : undefined}
      className={cn('ui-check', mixed && 'is-mixed', className)}
      {...rest}
    />
  )
})

export const Radio = forwardRef<HTMLInputElement, Omit<InputHTMLAttributes<HTMLInputElement>, 'type'>>(
  function Radio({ className, ...rest }, ref) {
    return <input ref={ref} type="radio" className={cn('ui-radio', className)} {...rest} />
  },
)

export const Switch = forwardRef<
  HTMLInputElement,
  Omit<InputHTMLAttributes<HTMLInputElement>, 'type' | 'role'>
>(function Switch({ className, ...rest }, ref) {
  return <input ref={ref} type="checkbox" role="switch" className={cn('ui-switch', className)} {...rest} />
})

export function Choice({
  control,
  title,
  desc,
  className,
}: {
  control: ReactNode
  title: ReactNode
  desc?: ReactNode
  className?: string
}) {
  return (
    <label className={cn('ui-choice', className)}>
      {control}
      <span className="ui-choice__text">
        <span className="ui-choice__title">{title}</span>
        {desc ? <span className="ui-choice__desc">{desc}</span> : null}
      </span>
    </label>
  )
}

export function Badge({
  tone,
  dot,
  small,
  children,
  className,
}: {
  tone?: 'primary' | 'success' | 'warning' | 'danger' | 'outline'
  dot?: boolean
  small?: boolean
  children: ReactNode
  className?: string
}) {
  return (
    <span className={cn('ui-badge', tone && `ui-badge--${tone}`, small && 'ui-badge--sm', className)}>
      {dot ? <span className="ui-badge__dot" /> : null}
      {children}
    </span>
  )
}

export function Tag({
  children,
  onRemove,
  removeLabel = 'Remove',
  pressed,
  onToggle,
}: {
  children: ReactNode
  onRemove?: () => void
  removeLabel?: string
  pressed?: boolean
  onToggle?: () => void
}) {
  if (onToggle) {
    return (
      <button type="button" className="ui-tag ui-tag--selectable" aria-pressed={pressed} onClick={onToggle}>
        {children}
      </button>
    )
  }
  return (
    <span className={cn('ui-tag', onRemove && 'ui-tag--removable')}>
      {children}
      {onRemove ? (
        <button type="button" className="ui-tag__remove" aria-label={removeLabel} onClick={onRemove}>
          <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
            <path d="M18 6 6 18M6 6l12 12" />
          </svg>
        </button>
      ) : null}
    </span>
  )
}

export type AvatarTone = 1 | 2 | 3 | 4 | 5 | 6
export function Avatar({
  initials,
  tone,
  size,
  pending,
  src,
  icon,
  className,
}: {
  initials: string
  icon?: ReactNode
  tone?: AvatarTone
  size?: 'sm' | 'lg'
  pending?: boolean
  src?: string
  className?: string
}) {
  return (
    <span
      className={cn(
        'ui-avatar',
        size && `ui-avatar--${size}`,
        tone && `ui-avatar--${tone}`,
        pending && 'ui-avatar--pending',
        className,
      )}
    >
      {src ? <img src={src} alt="" /> : (icon ?? initials)}
    </span>
  )
}

export function AvatarGroup({ children }: { children: ReactNode }) {
  return <span className="ui-avatar-group">{children}</span>
}

/** Stable avatar tone derived from a string (id/email). */
export function toneFor(key: string): AvatarTone {
  let h = 0
  for (const ch of key) h = (h * 31 + ch.charCodeAt(0)) >>> 0
  return ((h % 6) + 1) as AvatarTone
}

export function initialsOf(name: string): string {
  const parts = name.trim().split(/\s+/).filter(Boolean)
  if (parts.length === 0) return '?'
  const first = parts[0] ?? ''
  const last = parts.length > 1 ? (parts[parts.length - 1] ?? '') : ''
  return ((first[0] ?? '') + (last[0] ?? '')).toUpperCase()
}

export type SegItem<T extends string> = { value: T; label: ReactNode; count?: ReactNode }

export function Segmented<T extends string>({
  items,
  value,
  onChange,
  label,
  size,
  mode = 'pressed',
  className,
}: {
  items: SegItem<T>[]
  value: T
  onChange: (v: T) => void
  label: string
  size?: 'sm'
  mode?: 'pressed' | 'tabs'
  className?: string
}) {
  return (
    <div
      className={cn('ui-seg', size === 'sm' && 'ui-seg--sm', className)}
      role={mode === 'tabs' ? 'tablist' : 'group'}
      aria-label={label}
    >
      {items.map((it) => (
        <button
          key={it.value}
          type="button"
          role={mode === 'tabs' ? 'tab' : undefined}
          className="ui-seg__item"
          {...(mode === 'tabs'
            ? { 'aria-selected': it.value === value }
            : { 'aria-pressed': it.value === value })}
          onClick={() => onChange(it.value)}
        >
          {it.label}
          {it.count !== undefined ? <span className="ui-seg__count">{it.count}</span> : null}
        </button>
      ))}
    </div>
  )
}

export function Progress({ percent, label }: { percent: number; label?: string }) {
  const p = Math.max(0, Math.min(100, Math.round(percent)))
  return (
    <span
      className="ui-progress"
      role="progressbar"
      aria-valuenow={p}
      aria-valuemin={0}
      aria-valuemax={100}
      aria-label={label}
    >
      {/* Allowed by the design: progress bar width in % */}
      <span style={{ width: `${p}%` }} />
    </span>
  )
}

export function Kbd({ children }: { children: ReactNode }) {
  return <kbd className="ui-kbd">{children}</kbd>
}

export function Skeleton({
  width,
  circle,
  className,
}: {
  width?: string
  circle?: boolean
  className?: string
}) {
  return (
    <span
      aria-hidden="true"
      className={cn('ui-skeleton', circle && 'ui-skeleton--circle', className)}
      style={width ? { width } : undefined}
    />
  )
}

export const PasswordInput = forwardRef<
  HTMLInputElement,
  InputProps & { showLabel: string; hideLabel: string }
>(function PasswordInput({ showLabel, hideLabel, className, ...rest }, ref) {
  const [shown, setShown] = useState(false)
  return (
    <span className="ui-input-wrap">
      <Input ref={ref} className={cn('has-action', className)} type={shown ? 'text' : 'password'} {...rest} />
      <Button
        variant="ghost"
        size="sm"
        icon
        className="ui-input-wrap__action"
        aria-label={shown ? hideLabel : showLabel}
        disabled={rest.disabled}
        onClick={() => setShown((v) => !v)}
      >
        {shown ? <IconEyeOff /> : <IconEye />}
      </Button>
    </span>
  )
})
