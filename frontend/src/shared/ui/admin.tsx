import { Fragment, type ButtonHTMLAttributes, type HTMLAttributes, type ReactNode } from 'react'
import { cn } from '../lib/cn'
import { IconCheck, IconChevronDown, IconInfo, IconWarning } from './icons'

export function TreeToggle({
  expanded,
  label,
  ...rest
}: { expanded: boolean; label: string } & Omit<ButtonHTMLAttributes<HTMLButtonElement>, 'children'>) {
  return (
    <button type="button" className="ui-tree__toggle" aria-expanded={expanded} aria-label={label} {...rest}>
      <IconChevronDown />
    </button>
  )
}

export function TreeCell({
  level = 1,
  toggle,
  children,
}: {
  level?: 1 | 2 | 3
  toggle?: ReactNode
  children: ReactNode
}) {
  return (
    <div className={cn('ui-tree', level === 2 && 'ui-tree--l2', level === 3 && 'ui-tree--l3')}>
      {toggle ?? <span className="ui-tree__leaf" aria-hidden="true" />}
      {children}
    </div>
  )
}

export function DescriptionList({ items }: { items: Array<{ label: ReactNode; value: ReactNode }> }) {
  return (
    <dl className="ui-dl">
      {items.map((item, index) => (
        <Fragment key={index}>
          <dt>{item.label}</dt>
          <dd>{item.value}</dd>
        </Fragment>
      ))}
    </dl>
  )
}

export function Mono({ children }: { children: ReactNode }) {
  return <span className="ui-mono">{children}</span>
}

export function DiffTable({
  field,
  before,
  after,
  rows,
  emptyLabel,
}: {
  field: string
  before: string
  after: string
  rows: Array<{ field: ReactNode; before?: ReactNode; after?: ReactNode }>
  emptyLabel: string
}) {
  return (
    <table className="ui-diff">
      <thead>
        <tr>
          <th>{field}</th>
          <th>{before}</th>
          <th>{after}</th>
        </tr>
      </thead>
      <tbody>
        {rows.map((row, index) => (
          <tr key={index}>
            <td>{row.field}</td>
            <td className="ui-diff__old">
              {row.before ?? <span className="ui-diff__none">{emptyLabel}</span>}
            </td>
            <td className="ui-diff__new">
              {row.after ?? <span className="ui-diff__none">{emptyLabel}</span>}
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}

export function PopoverPanel({
  title,
  actions,
  footer,
  children,
  className,
}: {
  title: ReactNode
  actions?: ReactNode
  footer?: ReactNode
  children: ReactNode
  className?: string
}) {
  return (
    <div className={cn('ui-popover', className)}>
      <div className="ui-popover__head">
        <h3 className="ui-popover__title">{title}</h3>
        {actions ? <span className="ui-spacer">{actions}</span> : null}
      </div>
      {children}
      {footer ? <div className="ui-popover__foot">{footer}</div> : null}
    </div>
  )
}

export function NotifItem({
  icon,
  unread,
  unreadLabel,
  time,
  children,
  ...rest
}: {
  icon: ReactNode
  unread?: boolean
  unreadLabel: string
  time: string
  children: ReactNode
} & HTMLAttributes<HTMLDivElement>) {
  return (
    <div className={cn('ui-notif', unread && 'is-unread')} {...rest}>
      <span className="ui-notif__icon" aria-hidden="true">
        {icon}
      </span>
      <span className="ui-notif__body">
        <span className="ui-notif__text">{children}</span>
        <span className="ui-notif__time">{time}</span>
      </span>
      {unread ? <span className="ui-sr-only">{unreadLabel}</span> : null}
    </div>
  )
}

export function NotifList({ boxed, children }: { boxed?: boolean; children: ReactNode }) {
  return <div className={cn('ui-notif-list', boxed && 'ui-notif-list--boxed')}>{children}</div>
}

export function StrengthMeter({ level }: { level: 0 | 1 | 2 | 3 | 4 }) {
  return (
    <div className={cn('ui-meter', level >= 2 && `ui-meter--${level}`)} aria-hidden="true">
      <span />
      <span />
      <span />
      <span />
    </div>
  )
}

export function Checklist({ items, id }: { items: Array<{ label: ReactNode; ok?: boolean }>; id?: string }) {
  return (
    <ul id={id} className="ui-checklist">
      {items.map((item, index) => (
        <li key={index} className={cn(item.ok && 'is-ok')}>
          {item.ok ? <IconCheck /> : <span className="ui-tree__leaf" aria-hidden="true" />}
          {item.label}
        </li>
      ))}
    </ul>
  )
}

export function Steps({
  steps,
  current,
  label,
  size,
}: {
  steps: string[]
  current: number
  label?: string
  size?: 'sm'
}) {
  return (
    <ol className={cn('ui-steps', size === 'sm' && 'ui-steps--sm')} aria-label={label}>
      {steps.map((label, index) => {
        const done = index < current
        const active = index === current
        return (
          <li
            key={index}
            className={cn('ui-step', done && 'is-done', active && 'is-current')}
            aria-current={active ? 'step' : undefined}
          >
            <span className="ui-step__num">{done ? <IconCheck /> : index + 1}</span>
            {label}
          </li>
        )
      })}
    </ol>
  )
}

export function Dropzone({
  icon,
  title,
  text,
  state,
  onOpen,
  onFiles,
}: {
  icon: ReactNode
  title: ReactNode
  text?: ReactNode
  state?: 'dragover' | 'error'
  onOpen: () => void
  onFiles: (files: FileList) => void
}) {
  return (
    <div
      role="button"
      tabIndex={0}
      className={cn('ui-dropzone', state === 'dragover' && 'is-dragover', state === 'error' && 'is-error')}
      onClick={onOpen}
      onKeyDown={(event) => {
        if (event.key === 'Enter' || event.key === ' ') {
          event.preventDefault()
          onOpen()
        }
      }}
      onDragOver={(event) => event.preventDefault()}
      onDrop={(event) => {
        event.preventDefault()
        if (event.dataTransfer.files.length > 0) {
          onFiles(event.dataTransfer.files)
        }
      }}
    >
      <span className="ui-dropzone__icon">{icon}</span>
      <span className="ui-dropzone__title">{title}</span>
      {text ? <span>{text}</span> : null}
    </div>
  )
}

export function Banner({
  tone = 'warning',
  children,
  action,
}: {
  tone?: 'warning' | 'info'
  children: ReactNode
  action?: ReactNode
}) {
  return (
    <div className={cn('ui-banner', tone === 'info' && 'ui-banner--info')} role="status">
      {tone === 'info' ? <IconInfo /> : <IconWarning />}
      <span>{children}</span>
      {action ? <span className="ui-spacer">{action}</span> : null}
    </div>
  )
}

export function Dash({ children }: { children: ReactNode }) {
  return <div className="ui-dash">{children}</div>
}

export function Widget({ size, children }: { size?: 4 | 8 | 12; children: ReactNode }) {
  return <section className={cn('ui-card ui-widget', size && `ui-widget--${size}`)}>{children}</section>
}

export function Slot({ children }: { children: ReactNode }) {
  return <div className="ui-slot">{children}</div>
}

export function Stat({ value, label }: { value: ReactNode; label: ReactNode }) {
  return (
    <div className="ui-stat">
      <span className="ui-stat__value">{value}</span>
      <span className="ui-stat__label">{label}</span>
    </div>
  )
}

export function ItemList({ children }: { children: ReactNode }) {
  return <ul className="ui-list">{children}</ul>
}

export function ListItem({
  icon,
  title,
  sub,
  action,
}: {
  icon?: ReactNode
  title: ReactNode
  sub?: ReactNode
  action?: ReactNode
}) {
  return (
    <li className="ui-list__item">
      {icon}
      <span className="ui-list__text">
        <span>{title}</span>
        {sub ? <span className="ui-list__sub">{sub}</span> : null}
      </span>
      {action}
    </li>
  )
}

export function UploadPreview({ filled, children }: { filled?: boolean; children: ReactNode }) {
  return <span className={cn('ui-upload__preview', filled && 'ui-upload__preview--filled')}>{children}</span>
}
