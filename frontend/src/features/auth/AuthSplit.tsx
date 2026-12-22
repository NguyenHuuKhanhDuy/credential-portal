import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { SUPPORT_EMAIL } from '@/shared/config'
import { AppLink } from '@/shared/lib/AppLink'
import { Badge } from '@/shared/ui/controls'
import { ThemeToggleButton } from '@/shared/ui/domain'
import { LanguageSwitch } from '@/shared/ui/ErrorScreens'
import { IconActivity, IconArchive, IconArrowLeft, IconShield } from '@/shared/ui/icons'
import { useBrand } from '@/shared/lib/useBrand'
import { Brand } from '@/shared/ui/layout'

function Tile({
  icon,
  title,
  sub,
  badge,
  tone,
}: {
  icon: ReactNode
  title: string
  sub: string
  badge?: string
  tone?: 'warning' | 'success'
}) {
  return (
    <div className="ui-auth-split__tile">
      <span className="ui-device__icon">{icon}</span>
      <span className="ui-device__text">
        <span className="ui-device__title">{title}</span>
        <span className="ui-device__sub">{sub}</span>
      </span>
      {badge ? (
        <Badge tone={tone} dot className="ui-spacer">
          {badge}
        </Badge>
      ) : null}
    </div>
  )
}

/** Split layout of the sign-in family: brand panel on the left, form on the right. */
export function AuthSplit({ children, back }: { children: ReactNode; back?: boolean }) {
  const { t } = useTranslation('auth')
  const brand = useBrand()
  return (
    <div className="ui-auth-split">
      <aside className="kt dark ui-auth-split__brand" aria-hidden="true">
        <Brand plain large name={brand.name} mark={brand.mark} logo={brand.logo} sub={t('brandSub')} />
        <div className="ui-auth-split__tiles">
          <Tile
            icon={<IconArchive />}
            title={t('tiles.requests.title')}
            sub={t('tiles.requests.sub')}
            badge={t('tiles.requests.badge')}
            tone="warning"
          />
          <Tile icon={<IconShield />} title={t('tiles.roles.title')} sub={t('tiles.roles.sub')} />
          <Tile
            icon={<IconActivity />}
            title={t('tiles.audit.title')}
            sub={t('tiles.audit.sub')}
            badge={t('tiles.audit.badge')}
            tone="success"
          />
        </div>
        <div className="ui-auth-split__status">
          <span>
            <span className="ui-dot ui-dot--success" />
            {t('status')}
          </span>
          <span>{t('version')}</span>
        </div>
      </aside>
      <main className="ui-auth-split__main" id="main">
        <div className="ui-auth__top">
          <LanguageSwitch />
          <ThemeToggleButton soft />
        </div>
        <div className="ui-auth-split__form">
          {back ? (
            <AppLink to="/login" className="ui-link ui-link--muted ui-back-link">
              <IconArrowLeft />
              {t('backToLogin')}
            </AppLink>
          ) : null}
          {children}
        </div>
        <p className="ui-auth__foot ui-meta">
          {t('support')}{' '}
          <a className="ui-link" href={`mailto:${SUPPORT_EMAIL}`}>
            {SUPPORT_EMAIL}
          </a>
        </p>
      </main>
    </div>
  )
}

export function AuthHeading({ title, desc }: { title: string; desc?: ReactNode }) {
  return (
    <div>
      <h1 className="ui-auth__title">{title}</h1>
      {desc ? <p className="ui-auth__desc">{desc}</p> : null}
    </div>
  )
}

/** Renders a translated string that contains <strong> from a trusted locale file with escaped values. */
export function Rich({ html }: { html: string }) {
  return <span dangerouslySetInnerHTML={{ __html: html }} />
}

export function escapeHtml(value: string): string {
  return value.replace(
    /[&<>"']/g,
    (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[c] ?? c,
  )
}
