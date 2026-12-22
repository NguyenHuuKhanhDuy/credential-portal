import type { ReactNode, TableHTMLAttributes } from 'react'
import { AppLink } from '../lib/AppLink'
import { cn } from '../lib/cn'
import { Avatar, type AvatarTone } from './controls'

export function TableWrap({ children }: { children: ReactNode }) {
  return <div className="ui-table-wrap">{children}</div>
}

export function Table({
  compact,
  wide,
  className,
  ...rest
}: TableHTMLAttributes<HTMLTableElement> & { compact?: boolean; wide?: boolean }) {
  return (
    <table
      className={cn('ui-table', compact && 'ui-table--compact', wide && 'ui-table--wide', className)}
      {...rest}
    />
  )
}

export function CellUser({
  name,
  sub,
  initials,
  tone,
  pending,
  href,
}: {
  name: string
  sub: string
  initials: string
  tone?: AvatarTone
  pending?: boolean
  /** Makes the name a link to the details page. */
  href?: { to: string; params: Record<string, string> }
}) {
  return (
    <div className="ui-cell-user">
      <Avatar initials={initials} tone={tone} pending={pending} />
      <div>
        <div className="ui-cell-user__name">
          {href ? (
            <AppLink to={href.to} params={href.params} className="ui-cell-link">
              {name}
            </AppLink>
          ) : (
            name
          )}
        </div>
        <div className="ui-cell-user__sub">{sub}</div>
      </div>
    </div>
  )
}

export function FilterBar({ label, children }: { label?: ReactNode; children: ReactNode }) {
  return (
    <div className="ui-filterbar">
      {label ? <span className="ui-filterbar__label">{label}</span> : null}
      {children}
    </div>
  )
}

export function StatusText({
  tone,
  children,
}: {
  tone: 'success' | 'warning' | 'danger'
  children: ReactNode
}) {
  return <span className={cn('ui-status-text', `ui-status-text--${tone}`)}>{children}</span>
}

/** Column header with a percentage width (the one inline style the design allows). */
export function Th({ width, num, children }: { width?: number; num?: boolean; children?: ReactNode }) {
  return (
    <th scope="col" className={num ? 'ui-num' : undefined} style={width ? { width: `${width}%` } : undefined}>
      {children}
    </th>
  )
}
