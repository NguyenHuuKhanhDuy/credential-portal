import type { KeyboardEvent, ReactNode } from 'react'
import { IconCheck } from '@/shared/ui/icons'

/** Arrow keys move the choice and the focus between the radios of a group. */
export function moveRadio(event: KeyboardEvent<HTMLElement>) {
  const step = event.key === 'ArrowDown' || event.key === 'ArrowRight' ? 1 : -1
  if (!['ArrowDown', 'ArrowRight', 'ArrowUp', 'ArrowLeft'].includes(event.key)) {
    return
  }
  const radios = [
    ...event.currentTarget.querySelectorAll<HTMLButtonElement>('[role="radio"]:not([aria-disabled="true"])'),
  ]
  const at = radios.indexOf(document.activeElement as HTMLButtonElement)
  const next = radios[(at + step + radios.length) % radios.length] ?? radios[0]
  if (next) {
    event.preventDefault()
    next.focus()
    next.click()
  }
}

export function RadioCard({
  title,
  sub,
  checked,
  disabled,
  tabStop,
  onSelect,
  children,
}: {
  title: ReactNode
  sub?: ReactNode
  checked: boolean
  disabled?: boolean
  /** The one radio of the group that Tab reaches. */
  tabStop?: boolean
  onSelect: () => void
  children?: ReactNode
}) {
  return (
    <button
      type="button"
      className="ui-option ui-option--compact"
      role="radio"
      aria-checked={checked}
      aria-disabled={disabled || undefined}
      tabIndex={(tabStop ?? checked) ? 0 : -1}
      onClick={disabled ? undefined : onSelect}
    >
      <span className="ui-option__text">
        <span className="ui-option__title">{title}</span>
        {sub ? <span className="ui-option__sub">{sub}</span> : null}
        {children}
      </span>
      <span className="ui-option__mark" aria-hidden="true">
        {checked ? <IconCheck /> : null}
      </span>
    </button>
  )
}
