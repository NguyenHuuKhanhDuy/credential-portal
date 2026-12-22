import { Outlet, useLocation, useNavigate } from '@tanstack/react-router'
import { useTranslation } from 'react-i18next'
import { canUseAdminSite, signOut, useAuth } from '@/shared/auth/authStore'
import { AppLink } from '@/shared/lib/AppLink'
import { Avatar, Button, initialsOf, toneFor } from '@/shared/ui/controls'
import { ErrNotFound } from '@/shared/ui/ErrorScreens'
import { IconBell, IconExternal, IconUser } from '@/shared/ui/icons'
import { NotificationBell } from '@/features/notifications/NotificationBell'
import { useBrand } from '@/shared/lib/useBrand'
import { Brand, Container, StaffHeader } from '@/shared/ui/layout'
import { MaintenanceBanner } from '@/shared/ui/MaintenanceBanner'
import { Menu, MenuItem, MenuLabel, MenuSeparator, TooltipProvider } from '@/shared/ui/overlays'

export function StaffShell() {
  const { t } = useTranslation()
  const { me } = useAuth()
  const navigate = useNavigate()
  const brand = useBrand()

  return (
    <TooltipProvider>
      <a className="ui-skip" href="#main">
        {t('skipToContent')}
      </a>
      <MaintenanceBanner />
      <div className="ui-site">
        <StaffHeader
          brand={<Brand plain name={brand.name} mark={brand.mark} logo={brand.logo} sub={t('brand.staff')} />}
          nav={
            <>
              <AppLink to="/settings" activeProps={{ 'aria-current': 'page' }}>
                {t('staffNav.settings')}
              </AppLink>
            </>
          }
          tools={
            <>
              {canUseAdminSite(me) ? (
                <a href="/admin/users" className="ui-btn ui-btn--ghost">
                  {t('goAdminSite')}
                  <IconExternal />
                </a>
              ) : null}
              <NotificationBell allTo="/notifications" />
              <Menu
                trigger={
                  <Button variant="soft" pill aria-label={t('account')}>
                    <Avatar initials={initialsOf(me?.fullName ?? '')} tone={toneFor(me?.id ?? '')} />
                    {me?.fullName ?? ''}
                  </Button>
                }
              >
                <MenuLabel>{me?.email ?? ''}</MenuLabel>
                <MenuSeparator />
                <MenuItem
                  icon={<IconUser />}
                  onSelect={() => {
                    void navigate({ to: '/settings/profile' })
                  }}
                >
                  {t('account.menu.account', { ns: 'admin' })}
                </MenuItem>
                <MenuItem
                  icon={<IconBell />}
                  onSelect={() => {
                    void navigate({ to: '/notifications' })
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
            </>
          }
        />
        <Container>
          <Outlet />
        </Container>
      </div>
    </TooltipProvider>
  )
}

export function StaffNotFound() {
  const { pathname } = useLocation()
  return <ErrNotFound staff path={pathname} homeTo="/" />
}
