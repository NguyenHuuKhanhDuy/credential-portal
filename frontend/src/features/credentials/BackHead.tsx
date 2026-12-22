import type { ReactNode } from 'react'
import { AppLink } from '@/shared/lib/AppLink'
import { IconChevronLeft } from '@/shared/ui/icons'

/** The header of a page under a list: the way back, the title with what belongs to it, and the actions. */
export function BackHead({
  to,
  label,
  children,
  actions,
}: {
  to: string
  label: string
  children: ReactNode
  actions?: ReactNode
}) {
  return (
    <div className="ui-page-head ui-page-head--top">
      <AppLink to={to} className="ui-btn ui-btn--secondary ui-btn--icon" aria-label={label}>
        <IconChevronLeft />
      </AppLink>
      <div>{children}</div>
      {actions ? <div className="ui-toolbar ui-spacer">{actions}</div> : null}
    </div>
  )
}
