import { Popover as RPopover } from 'radix-ui'
import { forwardRef, useEffect, useRef, useState, type HTMLAttributes, type ReactNode } from 'react'
import { AppLink } from '../lib/AppLink'
import { cn } from '../lib/cn'
import { Avatar, type AvatarTone } from './controls'
import { IconChevronDown, IconChevronRight } from './icons'
import { Tooltip } from './overlays'

/** A navigation label; when the kit cuts it with an ellipsis the full text is added as a title, otherwise there is none. */
function NavLabel({ children }: { children: string }) {
  const [node, setNode] = useState<HTMLSpanElement | null>(null)
  const [cut, setCut] = useState(false)

  useEffect(() => {
    if (!node) {
      return
    }
    const check = () => {
      setCut(node.scrollWidth > node.clientWidth)
    }
    const observer = new ResizeObserver(check)
    observer.observe(node)
    const frame = requestAnimationFrame(check)
    return () => {
      cancelAnimationFrame(frame)
      observer.disconnect()
    }
  }, [node, children])

  return (
    <span ref={setNode} className="ui-nav__label" title={cut ? children : undefined}>
      {children}
    </span>
  )
}

export function AppShell({ sidebar, children }: { sidebar: ReactNode; children: ReactNode }) {
  return (
    <div className="ui-app">
      {sidebar}
      <main className="ui-panel" id="main">
        {children}
      </main>
    </div>
  )
}

export function Brand({
  name,
  sub,
  mark = 'N',
  logo,
  large,
  plain,
}: {
  name: string
  sub: string
  mark?: string
  logo?: string | null
  large?: boolean
  plain?: boolean
}) {
  return (
    <div className={cn('ui-brand', large && 'ui-brand--lg', plain && 'ui-brand--plain')}>
      <span className="ui-brand__mark">{logo ? <img src={logo} alt="" /> : mark}</span>
      <span className="ui-brand__text">
        <span className="ui-brand__name">{name}</span>
        <span className="ui-brand__sub">{sub}</span>
      </span>
    </div>
  )
}

export function Sidebar({
  collapsed,
  onToggle,
  brandName,
  brandSub,
  brandMark = 'N',
  brandLogo,
  nav,
  footAction,
  user,
  collapseLabel,
  expandLabel,
  shortcutHint,
}: {
  collapsed: boolean
  onToggle: () => void
  brandName: string
  brandSub: string
  brandMark?: string
  brandLogo?: string | null
  nav: ReactNode
  footAction: ReactNode
  user: ReactNode
  collapseLabel: string
  expandLabel: string
  shortcutHint: string
}) {
  const icon = (
    <span className="ui-sidebar__collapse-icon">
      <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" aria-hidden="true">
        {collapsed ? (
          <>
            <path d="m6 17 5-5-5-5" />
            <path d="m13 17 5-5-5-5" />
          </>
        ) : (
          <>
            <path d="m11 17-5-5 5-5" />
            <path d="m18 17-5-5 5-5" />
          </>
        )}
      </svg>
    </span>
  )
  return (
    <aside className={cn('ui-sidebar', collapsed && 'ui-sidebar--collapsed')}>
      <div className="ui-brand">
        <span className="ui-brand__mark">{brandLogo ? <img src={brandLogo} alt="" /> : brandMark}</span>
        {collapsed ? null : (
          <span className="ui-brand__text">
            <span className="ui-brand__name">{brandName}</span>
            <span className="ui-brand__sub">{brandSub}</span>
          </span>
        )}
      </div>
      <nav className="ui-nav" aria-label="Main">
        {nav}
      </nav>
      <div className="ui-sidebar__foot">
        {footAction}
        {user}
        <div className="ui-sidebar__foot-sep" role="separator" />
        {collapsed ? (
          <Tooltip label={expandLabel} hint={shortcutHint} side="right">
            <button
              type="button"
              className="ui-sidebar__collapse"
              aria-label={expandLabel}
              aria-keyshortcuts="Control+B"
              aria-expanded="false"
              onClick={onToggle}
            >
              {icon}
            </button>
          </Tooltip>
        ) : (
          <button
            type="button"
            className="ui-sidebar__collapse"
            aria-keyshortcuts="Control+B"
            aria-expanded="true"
            onClick={onToggle}
          >
            {icon}
            {collapseLabel}
            <kbd className="ui-kbd">{shortcutHint}</kbd>
          </button>
        )}
      </div>
    </aside>
  )
}

export function PanelBody({ children }: { children: ReactNode }) {
  return (
    <div className="ui-panel__body" id="main-scroll">
      {children}
    </div>
  )
}

export function NavSection({ children, collapsed }: { children: string; collapsed?: boolean }) {
  return collapsed ? (
    <div className="ui-nav__section" role="separator" aria-label={children} />
  ) : (
    <div className="ui-nav__section">{children}</div>
  )
}

export function NavItem({
  to,
  icon,
  label,
  count,
  collapsed,
  dot,
}: {
  to: string
  icon: ReactNode
  label: string
  count?: number
  collapsed?: boolean
  dot?: boolean
}) {
  const link = (
    <AppLink
      to={to}
      className="ui-nav__item"
      activeProps={{ 'aria-current': 'page' }}
      aria-label={collapsed ? label : undefined}
    >
      {icon}
      {collapsed ? null : <NavLabel>{label}</NavLabel>}
      {!collapsed && count !== undefined ? <span className="ui-nav__count">{count}</span> : null}
      {collapsed && dot ? <span className="ui-nav__dot" /> : null}
    </AppLink>
  )
  return collapsed ? (
    <Tooltip label={label} side="right">
      {link}
    </Tooltip>
  ) : (
    link
  )
}

export const UserChip = forwardRef<
  HTMLDivElement,
  HTMLAttributes<HTMLDivElement> & {
    name: string
    email: string
    initials: string
    tone?: AvatarTone
    collapsed?: boolean
  }
>(function UserChip({ name, email, initials, tone, collapsed, ...rest }, ref) {
  return (
    <div ref={ref} className="ui-user-chip" aria-label={collapsed ? name : undefined} {...rest}>
      <Avatar initials={initials} tone={tone} />
      {collapsed ? null : (
        <span className="ui-user-chip__text">
          <span className="ui-user-chip__name">{name}</span>
          <span className="ui-user-chip__sub">{email}</span>
        </span>
      )}
    </div>
  )
})

export function Topbar({ crumbs, children }: { crumbs: ReactNode; children?: ReactNode }) {
  return (
    <header className="ui-topbar">
      <div className="ui-crumbs">{crumbs}</div>
      {children}
    </header>
  )
}

export function Crumb({ to, children }: { to?: string; children: ReactNode }) {
  return to ? <AppLink to={to}>{children}</AppLink> : <strong>{children}</strong>
}

export function CrumbSep() {
  return <IconChevronRight />
}

/** `split`: the page itself does not scroll; the two columns of its `.ui-tpl` each do. */
export function Page({ children, split }: { children: ReactNode; split?: boolean }) {
  return <div className={cn('ui-page', split && 'ui-page--split')}>{children}</div>
}

export function PageHead({
  title,
  desc,
  actions,
  top,
}: {
  title: ReactNode
  desc?: ReactNode
  actions?: ReactNode
  top?: boolean
}) {
  return (
    <div className={cn('ui-page-head', top && 'ui-page-head--top')}>
      <div>
        <h1 className="ui-page-title">{title}</h1>
        {desc ? <p className="ui-page-desc">{desc}</p> : null}
      </div>
      {actions ? <div className="ui-toolbar ui-spacer">{actions}</div> : null}
    </div>
  )
}

export function Toolbar({
  children,
  tight,
  className,
}: {
  children: ReactNode
  tight?: boolean
  className?: string
}) {
  return <div className={cn('ui-toolbar', tight && 'ui-toolbar--tight', className)}>{children}</div>
}

export function Spacer({ children, className }: { children: ReactNode; className?: string }) {
  return <div className={cn('ui-spacer', className)}>{children}</div>
}

export function Split({ aside, children }: { aside: ReactNode; children: ReactNode }) {
  return (
    <div className="ui-split">
      <section className="ui-split__aside">{aside}</section>
      <section className="ui-split__main">{children}</section>
    </div>
  )
}

export function Card({
  title,
  desc,
  actions,
  footer,
  children,
}: {
  title?: ReactNode
  desc?: ReactNode
  actions?: ReactNode
  footer?: ReactNode
  children?: ReactNode
}) {
  return (
    <div className="ui-card">
      {title ? (
        <div className="ui-card__header">
          <div>
            <h3 className="ui-card__title">{title}</h3>
            {desc ? <p className="ui-card__desc">{desc}</p> : null}
          </div>
          {actions ? <div className="ui-card__actions">{actions}</div> : null}
        </div>
      ) : null}
      {children ? <div className="ui-card__body">{children}</div> : null}
      {footer ? <div className="ui-card__footer">{footer}</div> : null}
    </div>
  )
}

export function StaffHeader({ brand, nav, tools }: { brand: ReactNode; nav: ReactNode; tools: ReactNode }) {
  return (
    <header className="ui-header">
      {brand}
      <nav className="ui-topnav" aria-label="Main">
        {nav}
      </nav>
      <div className="ui-toolbar ui-spacer">{tools}</div>
    </header>
  )
}

export function Container({ children }: { children: ReactNode }) {
  return (
    <div className="ui-container" id="main">
      {children}
    </div>
  )
}

export function SettingsLayout({
  nav,
  children,
  label = 'Settings',
}: {
  nav: ReactNode
  children: ReactNode
  label?: string
}) {
  return (
    <div className="ui-settings-layout">
      <nav className="ui-nav ui-settings-layout__nav" aria-label={label}>
        {nav}
      </nav>
      <div className="ui-settings-layout__main">{children}</div>
    </div>
  )
}

export function SettingsSection({ title, children }: { title?: ReactNode; children: ReactNode }) {
  return (
    <section>
      {title ? <h2 className="ui-section-title">{title}</h2> : null}
      <div className="ui-settings">{children}</div>
    </section>
  )
}

export function Setting({
  title,
  desc,
  children,
  controlClassName,
  id,
  dirty,
}: {
  title: ReactNode
  desc?: ReactNode
  children: ReactNode
  controlClassName?: string
  id?: string
  dirty?: boolean
}) {
  return (
    <div id={id} className={dirty ? 'ui-setting is-dirty' : 'ui-setting'}>
      <div className="ui-setting__label">
        <span className="ui-setting__title">{title}</span>
        {desc ? <span className="ui-setting__desc">{desc}</span> : null}
      </div>
      <div className={controlClassName ? `ui-setting__control ${controlClassName}` : 'ui-setting__control'}>
        {children}
      </div>
    </div>
  )
}

export type NavChild = { to: string; label: string }

/**
 * Nav item with sub-pages (one level only). Parent is a button that opens and closes the group; the group stays open
 * while one of its pages is current. Collapsed sidebar: icon only, the pages open in a flyout on hover or click.
 */
export function NavGroup({
  id,
  icon,
  label,
  items,
  collapsed,
  current,
  open,
  onOpenChange,
}: {
  id: string
  icon: ReactNode
  label: string
  items: NavChild[]
  collapsed?: boolean
  current: boolean
  open: boolean
  onOpenChange: (open: boolean) => void
}) {
  const [flyout, setFlyout] = useState(false)
  const timer = useRef<ReturnType<typeof setTimeout> | null>(null)
  const className = current
    ? 'ui-nav__item ui-nav__item--parent has-current'
    : 'ui-nav__item ui-nav__item--parent'

  const hover = (value: boolean) => {
    if (timer.current) {
      clearTimeout(timer.current)
    }
    timer.current = setTimeout(() => setFlyout(value), value ? 80 : 160)
  }

  if (collapsed) {
    return (
      <div className="ui-nav__group">
        <RPopover.Root open={flyout} onOpenChange={setFlyout}>
          <RPopover.Trigger asChild>
            <button
              type="button"
              className={className}
              aria-label={label}
              aria-haspopup="menu"
              aria-expanded={flyout}
              onMouseEnter={() => hover(true)}
              onMouseLeave={() => hover(false)}
            >
              {icon}
            </button>
          </RPopover.Trigger>
          <RPopover.Portal>
            <RPopover.Content
              side="right"
              align="start"
              sideOffset={8}
              className="ui-menu ui-nav__flyout"
              role="menu"
              aria-label={label}
              onMouseEnter={() => hover(true)}
              onMouseLeave={() => hover(false)}
              onOpenAutoFocus={(event) => event.preventDefault()}
            >
              <div className="ui-menu__label">{label}</div>
              {items.map((item) => (
                <AppLink
                  key={item.to}
                  to={item.to}
                  className="ui-menu__item"
                  role="menuitem"
                  activeProps={{ 'aria-current': 'page' }}
                  onClick={() => setFlyout(false)}
                >
                  {item.label}
                </AppLink>
              ))}
            </RPopover.Content>
          </RPopover.Portal>
        </RPopover.Root>
      </div>
    )
  }

  const expanded = open || current
  return (
    <div className="ui-nav__group">
      <button
        type="button"
        className={className}
        aria-expanded={expanded}
        aria-controls={id}
        onClick={() => onOpenChange(!expanded)}
      >
        {icon}
        <NavLabel>{label}</NavLabel>
        <IconChevronDown className="ui-nav__chev" />
      </button>
      <div id={id} className="ui-nav__sub" hidden={!expanded}>
        {items.map((item) => (
          <AppLink
            key={item.to}
            to={item.to}
            className="ui-nav__item"
            activeProps={{ 'aria-current': 'page' }}
          >
            <NavLabel>{item.label}</NavLabel>
          </AppLink>
        ))}
      </div>
    </div>
  )
}
