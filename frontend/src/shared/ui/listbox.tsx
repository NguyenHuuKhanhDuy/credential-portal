import { Popover as RPopover } from 'radix-ui'
import { useId, useRef, useState, type KeyboardEvent, type ReactNode } from 'react'
import { cn } from '../lib/cn'
import { IconCheck, IconChevronDown, IconLock } from './icons'

export type ListOption = {
  value: string
  title: string
  sub?: string
  /** Set when the option cannot be picked; it stays focusable so the reason can be read. */
  reason?: string
}

/** The line that says why something is out of reach. */
export function Reason({ children }: { children: ReactNode }) {
  return (
    <span className="ui-reason">
      <IconLock />
      {children}
    </span>
  )
}

/** A select drawn by us, so that options can carry a second line or a reason for being blocked. */
export function ListSelect({
  id,
  labelledBy,
  options,
  value,
  display,
  onChange,
  small,
  wide,
  disabled,
  placeholder,
  invalid,
  describedBy,
  onBlur,
}: {
  id?: string
  labelledBy: string
  options: ListOption[]
  value: string
  /** Text of the closed control when it differs from the option title. */
  display?: string
  onChange: (value: string) => void
  small?: boolean
  wide?: boolean
  disabled?: boolean
  /** Shown faded while nothing is picked. */
  placeholder?: string
  invalid?: boolean
  describedBy?: string
  /** Leaving the control; opening its own list does not count. */
  onBlur?: () => void
}) {
  const [open, setOpen] = useState(false)
  const listRef = useRef<HTMLDivElement>(null)
  const valueId = useId()
  const selected = options.find((o) => o.value === value)

  const items = () => Array.from(listRef.current?.querySelectorAll<HTMLElement>('[role="option"]') ?? [])

  const pick = (option: ListOption) => {
    if (option.reason) {
      return
    }
    onChange(option.value)
    setOpen(false)
  }

  const move = (event: KeyboardEvent, option: ListOption) => {
    const all = items()
    const at = all.indexOf(event.currentTarget as HTMLElement)
    const targets: Record<string, number> = {
      ArrowDown: Math.min(all.length - 1, at + 1),
      ArrowUp: Math.max(0, at - 1),
      Home: 0,
      End: all.length - 1,
    }
    if (event.key in targets) {
      event.preventDefault()
      all[targets[event.key]!]?.focus()
    } else if (event.key === 'Enter' || event.key === ' ') {
      event.preventDefault()
      pick(option)
    } else if (event.key === 'Tab') {
      setOpen(false)
    }
  }

  return (
    <RPopover.Root open={open} onOpenChange={setOpen} modal>
      <RPopover.Trigger asChild>
        <button
          type="button"
          id={id}
          className={cn('ui-input ui-select', small && 'ui-input--sm')}
          aria-haspopup="listbox"
          aria-labelledby={`${labelledBy} ${valueId}`}
          aria-invalid={invalid || undefined}
          aria-describedby={describedBy}
          disabled={disabled}
          onBlur={(event) => {
            if (!event.relatedTarget?.closest('[role="listbox"]')) {
              onBlur?.()
            }
          }}
        >
          <span
            id={valueId}
            className={cn('ui-select__value', !selected && !display && placeholder && 'is-placeholder')}
          >
            {display ?? selected?.title ?? placeholder ?? ''}
          </span>
          <IconChevronDown />
        </button>
      </RPopover.Trigger>
      <RPopover.Portal>
        <RPopover.Content
          asChild
          align="start"
          sideOffset={6}
          collisionPadding={12}
          onOpenAutoFocus={(event) => {
            event.preventDefault()
            const all = items()
            const current = all.find((el) => el.getAttribute('aria-selected') === 'true')
            ;(current ?? all[0])?.focus()
          }}
        >
          <div
            ref={listRef}
            role="listbox"
            aria-labelledby={labelledBy}
            className={cn('ui-listbox', wide && 'ui-listbox--wide')}
            style={{ width: wide ? undefined : 'var(--radix-popover-trigger-width)' }}
          >
            {options.map((option) => (
              <div
                key={option.value}
                className="ui-listbox__opt"
                role="option"
                tabIndex={-1}
                aria-selected={option.reason ? undefined : option.value === value}
                aria-disabled={option.reason ? true : undefined}
                onClick={() => pick(option)}
                onKeyDown={(event) => move(event, option)}
              >
                <span className="ui-listbox__text">
                  <span className="ui-listbox__title">{option.title}</span>
                  {option.reason ? (
                    <Reason>{option.reason}</Reason>
                  ) : option.sub ? (
                    <span className="ui-listbox__sub">{option.sub}</span>
                  ) : null}
                </span>
                <span className="ui-listbox__tick">
                  {!option.reason && option.value === value ? <IconCheck /> : null}
                </span>
              </div>
            ))}
          </div>
        </RPopover.Content>
      </RPopover.Portal>
    </RPopover.Root>
  )
}
