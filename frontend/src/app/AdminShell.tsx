import { Outlet, useLocation, useMatches, useNavigate } from '@tanstack/react-router'
import { useEffect, useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import type { MenuItemDto } from '@/shared/api/generated/models'
import { useGetMeMenu } from '@/shared/api/generated/endpoints/me/me'
import { permissionGroup, permissionTitle } from '@/shared/i18n/permissions'
import { canUseAdminSite, hasPermission, signOut, useAuth } from '@/shared/auth/authStore'
import { AppLink } from '@/shared/lib/AppLink'
import {
  AppShell,
  Crumb,
  CrumbSep,
  NavGroup,
  NavItem,
  NavSection,
  PanelBody,
  Sidebar,
  Topbar,
  UserChip,
} from '@/shared/ui/layout'
import { ThemeToggleButton } from '@/shared/ui/domain'
import { MaintenanceBanner } from '@/shared/ui/MaintenanceBanner'
import { initialsOf, toneFor, Input } from '@/shared/ui/controls'
import { useGetMeAdminContact } from '@/shared/api/generated/endpoints/me/me'
import { LanguageSwitch, ErrForbidden, ErrNotFound } from '@/shared/ui/ErrorScreens'
import { IconBell, IconExternal, IconSearch, IconUser } from '@/shared/ui/icons'
import { CommandPalette } from '@/features/search/CommandPalette'
import { NotificationBell } from '@/features/notifications/NotificationBell'
import { Menu, MenuItem, MenuSeparator, TooltipProvider } from '@/shared/ui/overlays'
import { DetailCrumbProvider } from './detailCrumb'
import { menuIcon } from './menuIcons'
import { useBrand } from '@/shared/lib/useBrand'
import { useNavCollapsed } from './useNavCollapsed'
import { useNavGroupOpen } from './useNavGroupOpen'

function MenuNavGroup({
  item,
  collapsed,
  pathname,
  userId,
}: {
  item: MenuItemDto
  collapsed: boolean
  pathname: string
  userId: string | undefined
}) {
  const [open, setOpen] = useNavGroupOpen(userId, item.key ?? '')
  const children = item.children ?? []
  return (
    <NavGroup
      id={`nav-${item.key}`}
      icon={menuIcon(item.icon)}
      label={item.title ?? ''}
      collapsed={collapsed}
      current={children.some((child) => pathname.startsWith(child.path ?? '/\u0000'))}
      open={open}
      onOpenChange={setOpen}
      items={children.map((child) => ({ to: child.path ?? '/', label: child.title ?? '' }))}
    />
  )
}

type StaticData = { permission?: string; titleKey?: string }

export function AdminShell() {
  const { t } = useTranslation()
  const { me } = useAuth()
  const navigate = useNavigate()
  const [collapsed, toggle] = useNavCollapsed()
  const [paletteOpen, setPaletteOpen] = useState(false)
  const { pathname } = useLocation()
  const brand = useBrand()

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault()
        setPaletteOpen((open) => !open)
      }
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [])
  const [detailCrumb, setDetailCrumb] = useState<{ label: string; listTo: string; listLabel: string } | null>(
    null,
  )
  const menu = useGetMeMenu()
  const sections = menu.data?.data.data ?? []
  const matches = useMatches()
  const leaf = matches[matches.length - 1]
  const staticData = (leaf?.staticData ?? {}) as StaticData
  const pageTitle = staticData.titleKey ? t(staticData.titleKey) : ''
  const forbidden = !!staticData.permission && !hasPermission(me, staticData.permission)
  const sectionKey =
    sections.find((s) => s.items?.some((item) => item.key === staticData.titleKey?.replace('nav.', '')))
      ?.sectionKey ?? 'admin'

  // A module with a group of its own is named after the group, not after the section the group sits in.
  const groupTitle = staticData.titleKey?.startsWith('nav.credentials.') ? 'Credentials' : undefined
  const rootTitle = groupTitle ?? t(`section.${sectionKey}`)

  let crumbs: ReactNode = <Crumb>{rootTitle}</Crumb>
  if (pageTitle && detailCrumb) {
    crumbs = (
      <>
        {rootTitle} <CrumbSep /> <Crumb to={detailCrumb.listTo}>{detailCrumb.listLabel}</Crumb> <CrumbSep />{' '}
        <Crumb>{detailCrumb.label}</Crumb>
      </>
    )
  } else if (pageTitle) {
    crumbs = (
      <>
        {rootTitle} <CrumbSep /> <Crumb>{pageTitle}</Crumb>
      </>
    )
  }

  const nav = sections.map((section) => (
    <div key={section.sectionKey ?? 'root'}>
      {section.sectionKey ? (
        <NavSection collapsed={collapsed}>{t(`section.${section.sectionKey}`)}</NavSection>
      ) : null}
      {section.items?.map((item) =>
        item.children && item.children.length > 0 ? (
          <MenuNavGroup
            key={item.key}
            item={item}
            collapsed={collapsed}
            pathname={pathname}
            userId={me?.id}
          />
        ) : (
          <NavItem
            key={item.key}
            to={item.path ?? '/'}
            icon={menuIcon(item.icon)}
            label={item.title ?? ''}
            collapsed={collapsed}
          />
        ),
      )}
    </div>
  ))

  return (
    <DetailCrumbProvider value={{ crumb: detailCrumb, setCrumb: setDetailCrumb }}>
      <TooltipProvider>
        <a className="ui-skip" href="#main">
          {t('skipToContent')}
        </a>
        <AppShell
          sidebar={
            <Sidebar
              collapsed={collapsed}
              onToggle={toggle}
              collapseLabel={t('collapse')}
              expandLabel={t('expandNav')}
              shortcutHint="Ctrl B"
              brandName={brand.name}
              brandMark={brand.mark}
              brandLogo={brand.logo}
              brandSub={t('brand.admin')}
              nav={nav}
              footAction={
                collapsed ? (
                  <AppLink
                    to="/settings"
                    className="ui-btn ui-btn--secondary ui-btn--icon"
                    aria-label={t('goStaffSite')}
                  >
                    <IconExternal />
                  </AppLink>
                ) : (
                  <AppLink to="/settings" className="ui-btn ui-btn--secondary">
                    {t('goStaffSite')}
                    <IconExternal />
                  </AppLink>
                )
              }
              user={
                <Menu
                  align="start"
                  side="top"
                  trigger={
                    <UserChip
                      name={me?.fullName ?? ''}
                      email={me?.email ?? ''}
                      initials={initialsOf(me?.fullName ?? '')}
                      tone={toneFor(me?.id ?? '')}
                      collapsed={collapsed}
                      role="button"
                      tabIndex={0}
                    />
                  }
                >
                  <MenuItem
                    icon={<IconUser />}
                    onSelect={() => {
                      void navigate({ to: '/admin/account/profile' })
                    }}
                  >
                    {t('account.menu.account', { ns: 'admin' })}
                  </MenuItem>
                  <MenuItem
                    icon={<IconBell />}
                    onSelect={() => {
                      void navigate({ to: '/admin/notifications' })
                    }}
                  >
                    {t('account.menu.notifications', { ns: 'admin' })}
                  </MenuItem>
                  <MenuSeparator />
                  <MenuItem
                    danger
                    onSelect={() => {
                      void signOut()
                    }}
                  >
                    {t('signOut')}
                  </MenuItem>
                </Menu>
              }
            />
          }
        >
          <CommandPalette open={paletteOpen} onOpenChange={setPaletteOpen} />
          <MaintenanceBanner
            detailTo={hasPermission(me, 'settings.view') ? '/admin/settings/maintenance' : undefined}
          />
          <Topbar crumbs={crumbs}>
            <div className="ui-input-wrap ui-search ui-spacer">
              <IconSearch />
              <Input
                soft
                readOnly
                className="has-kbd"
                aria-label={t('quickSearch')}
                placeholder={t('searchPlaceholder')}
                onClick={() => setPaletteOpen(true)}
                onKeyDown={(e) => {
                  if (e.key === 'Enter' || e.key.length === 1) {
                    e.preventDefault()
                    setPaletteOpen(true)
                  }
                }}
              />
              <kbd className="ui-kbd ui-search__kbd">Ctrl K</kbd>
            </div>
            <LanguageSwitch />
            <ThemeToggleButton soft />
            <NotificationBell allTo="/admin/notifications" />
          </Topbar>
          <PanelBody>
            {forbidden ? (
              <ForbiddenInShell page={pageTitle} permission={staticData.permission ?? ''} />
            ) : (
              <Outlet />
            )}
          </PanelBody>
        </AppShell>
      </TooltipProvider>
    </DetailCrumbProvider>
  )
}

function ForbiddenInShell({ page, permission }: { page: string; permission: string }) {
  const { me } = useAuth()
  const contact = useGetMeAdminContact({ query: { retry: false, staleTime: 5 * 60_000 } })
  return (
    <ErrForbidden
      contact={contact.data?.data.data}
      page={page}
      permission={permissionTitle(permission)}
      group={permissionGroup(permission)}
      role={me?.roles?.join(', ') ?? ''}
      homeTo={canUseAdminSite(me) ? '/admin/users' : '/settings'}
    />
  )
}

export function AdminNotFound() {
  const { pathname } = useLocation()
  return <ErrNotFound path={pathname} homeTo="/" />
}
