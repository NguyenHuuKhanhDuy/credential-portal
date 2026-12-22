import { Outlet } from '@tanstack/react-router'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useAuth } from '@/shared/auth/authStore'
import { currentLanguage } from '@/shared/i18n'
import { Button } from '@/shared/ui/controls'
import { Alert } from '@/shared/ui/feedback'
import { IconBell, IconContrast, IconLock, IconUser } from '@/shared/ui/icons'
import { NavItem, Page, PageHead, SettingsLayout } from '@/shared/ui/layout'
import { EnableTwoFactorDialog } from '@/features/staff/TwoFactorDialogs'
import { SectionHeadContext } from './SectionHead'

function SectionNav({ base }: { base: string }) {
  const { t } = useTranslation('admin')
  return (
    <>
      <NavItem to={`${base}/profile`} icon={<IconUser />} label={t('account.sections.profile')} />
      <NavItem to={`${base}/appearance`} icon={<IconContrast />} label={t('account.sections.appearance')} />
      <NavItem to={`${base}/security`} icon={<IconLock />} label={t('account.sections.security')} />
      <NavItem to={`${base}/notifications`} icon={<IconBell />} label={t('account.sections.notifications')} />
    </>
  )
}

/** The account pages inside the admin site; the page title stands in for each section heading. */
export function AdminAccountShell() {
  const { t } = useTranslation('admin')
  return (
    <Page>
      <PageHead title={t('account.title')} desc={t('account.desc')} />
      <SettingsLayout label={t('account.navLabel')} nav={<SectionNav base="/admin/account" />}>
        <Outlet />
      </SettingsLayout>
    </Page>
  )
}

/** The same pages on the staff portal, with a heading above each section and the 2FA reminder on top. */
export function StaffSettingsShell() {
  const { t } = useTranslation('staff')
  const { me } = useAuth()
  const [enableOpen, setEnableOpen] = useState(false)
  const deadline = me?.twoFactorRequiredBy
    ? new Intl.DateTimeFormat(currentLanguage() === 'vi' ? 'vi-VN' : 'en-GB').format(
        new Date(me.twoFactorRequiredBy),
      )
    : ''
  return (
    <>
      <div>
        <h1 className="ui-display">{t('title')}</h1>
        <p className="ui-page-desc">{t('desc')}</p>
      </div>
      {me?.twoFactorRequired && !me.twoFactorEnabled ? (
        <Alert
          tone="warning"
          title={t('twoFactorAlert.title', { date: deadline })}
          actions={
            <Button variant="primary" size="sm" onClick={() => setEnableOpen(true)}>
              {t('twoFactorAlert.action')}
            </Button>
          }
        >
          {t('twoFactorAlert.text')}
        </Alert>
      ) : null}
      <SettingsLayout label={t('nav.label')} nav={<SectionNav base="/settings" />}>
        <SectionHeadContext.Provider value>
          <Outlet />
        </SectionHeadContext.Provider>
      </SettingsLayout>
      <EnableTwoFactorDialog open={enableOpen} onClose={() => setEnableOpen(false)} />
    </>
  )
}
