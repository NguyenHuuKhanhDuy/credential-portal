import { Outlet, useLocation } from '@tanstack/react-router'
import { useTranslation } from 'react-i18next'
import { Page, PageHead } from '@/shared/ui/layout'

const SECTIONS = [
  { path: 'company', key: 'company' },
  { path: 'security', key: 'security' },
  { path: 'maintenance', key: 'maintenance' },
  { path: 'email-templates', key: 'emailTemplates' },
] as const

/** Each section is a full page of its own; the sections are reached from the sidebar group, not from a menu inside the page. */
export function SettingsShell() {
  const { t } = useTranslation('admin')
  const { pathname } = useLocation()
  const section = SECTIONS.find((item) => pathname.endsWith(`/${item.path}`))?.key ?? 'company'
  return (
    <Page>
      <PageHead title={t(`settings.sections.${section}`)} desc={t(`settings.pageDesc.${section}`)} />
      <Outlet />
    </Page>
  )
}
