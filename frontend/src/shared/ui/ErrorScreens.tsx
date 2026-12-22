import { useTranslation } from 'react-i18next'
import { formatDateTime } from '../i18n'
import { AppLink } from '../lib/AppLink'
import { Avatar, Button, initialsOf, toneFor } from './controls'
import { IconAlert, IconBox, IconChevronDown, IconLock, IconSearchOff } from './icons'
import { Menu, MenuLabel, MenuRadioGroup, MenuRadioItem } from './overlays'
import { Flag } from './Flag'
import { DeviceItem, ErrorPage, IncidentCode, ThemeToggleButton } from './domain'
import { savePreferences } from '../auth/preferences'
import i18n, { LANGUAGES, LANGUAGE_NAMES, type Language, currentLanguage } from '../i18n'
import type { ReactNode } from 'react'

export function LanguageSwitch() {
  const { t } = useTranslation()
  const current = currentLanguage()
  const change = (value: string) => {
    const next = value as Language
    if (next === current) {
      return
    }
    void i18n.changeLanguage(next)
    void savePreferences({ language: next })
  }

  return (
    <div className="ui-lang">
      <Menu
        trigger={
          <button
            type="button"
            className="ui-btn ui-btn--soft ui-lang__btn"
            aria-label={t('languageCurrent', { name: LANGUAGE_NAMES[current] })}
          >
            <Flag language={current} />
            <span className="ui-lang__code">{current.toUpperCase()}</span>
            <span className="ui-lang__chev">
              <IconChevronDown />
            </span>
          </button>
        }
        label={t('languagePick')}
      >
        <MenuLabel>{t('language')}</MenuLabel>
        <MenuRadioGroup value={current} onValueChange={change}>
          {LANGUAGES.map((lng) => (
            <MenuRadioItem
              key={lng}
              value={lng}
              lang={lng}
              hint={lng.toUpperCase()}
              icon={<Flag language={lng} />}
            >
              {LANGUAGE_NAMES[lng]}
            </MenuRadioItem>
          ))}
        </MenuRadioGroup>
      </Menu>
    </div>
  )
}

/** Standalone page frame used by auth and full-page errors. */
export function CenteredFrame({ children, foot }: { children: ReactNode; foot?: ReactNode }) {
  return (
    <div className="ui-auth">
      <div className="ui-auth__top">
        <LanguageSwitch />
        <ThemeToggleButton soft />
      </div>
      <main className="ui-card ui-auth__card">{children}</main>
      {foot ? <p className="ui-auth__foot ui-meta">{foot}</p> : null}
    </div>
  )
}

export function ErrNotFound({
  path,
  homeTo = '/',
  staff,
}: {
  path?: string
  homeTo?: string
  staff?: boolean
}) {
  const { t } = useTranslation('errors')
  return (
    <ErrorPage
      icon={<IconSearchOff />}
      code={t('notFound.code')}
      title={t('notFound.title')}
      text={
        staff || !path ? (
          t('notFound.staffText')
        ) : (
          <span dangerouslySetInnerHTML={{ __html: t('notFound.text', { path: escapeHtml(path) }) }} />
        )
      }
      actions={
        <>
          <AppLink to={homeTo} className="ui-btn ui-btn--primary">
            {t('notFound.home')}
          </AppLink>
          <Button variant="secondary" onClick={() => history.back()}>
            {t('notFound.back')}
          </Button>
        </>
      }
    />
  )
}

export function ErrForbidden({
  page,
  permission,
  group,
  role,
  homeTo = '/',
  contact,
}: {
  page: string
  permission: string
  group: string
  role: string
  homeTo?: string
  contact?: { fullName?: string; email?: string; roleName?: string }
}) {
  const { t } = useTranslation('errors')
  return (
    <ErrorPage
      icon={<IconLock />}
      code={t('forbidden.code')}
      title={t('forbidden.title')}
      text={
        <span
          dangerouslySetInnerHTML={{
            __html: t('forbidden.text', {
              page: escapeHtml(page),
              permission: escapeHtml(permission),
              group: escapeHtml(group),
              role: escapeHtml(role),
            }),
          }}
        />
      }
      aside={
        contact?.email ? (
          <DeviceItem
            icon={<Avatar initials={initialsOf(contact.fullName ?? '')} tone={toneFor(contact.email)} />}
            title={contact.fullName ?? ''}
            sub={t('forbidden.contactSub', { role: contact.roleName ?? '' })}
            trailing={
              <a className="ui-btn ui-btn--secondary ui-btn--sm" href={`mailto:${contact.email}`}>
                {t('forbidden.contactEmail')}
              </a>
            }
          />
        ) : undefined
      }
      actions={
        <>
          <AppLink to={homeTo} className="ui-btn ui-btn--primary">
            {t('forbidden.home')}
          </AppLink>
          <Button variant="secondary" onClick={() => history.back()}>
            {t('forbidden.back')}
          </Button>
        </>
      }
    />
  )
}

export function ErrServer({ traceId, onRetry }: { traceId?: string; onRetry?: () => void }) {
  const { t } = useTranslation('errors')
  const { t: tc } = useTranslation()
  return (
    <CenteredFrame foot={t('support')}>
      <ErrorPage
        plain
        icon={<IconAlert />}
        iconTone="danger"
        code={t('server.code')}
        title={t('server.title')}
        text={t('server.text')}
        actions={
          <>
            <Button variant="primary" onClick={onRetry ?? (() => location.reload())}>
              {t('server.retry')}
            </Button>
            <a className="ui-btn ui-btn--secondary" href="/">
              {t('server.home')}
            </a>
          </>
        }
        meta={
          <IncidentCode
            label={t('server.incident')}
            code={traceId ?? fallbackIncidentCode()}
            extra={formatDateTime(new Date())}
            copyLabel={tc('copy')}
            copiedLabel={tc('copied')}
          />
        }
      />
    </CenteredFrame>
  )
}

export function ErrMaintenance() {
  const { t } = useTranslation('errors')
  return (
    <CenteredFrame foot={t('support')}>
      <ErrorPage
        plain
        icon={<IconBox />}
        iconTone="warning"
        code={t('maintenance.code')}
        title={t('maintenance.title')}
        text={t('maintenance.text')}
        actions={
          <Button variant="secondary" onClick={() => location.reload()}>
            {t('maintenance.reload')}
          </Button>
        }
      />
    </CenteredFrame>
  )
}

/** Client-side code for failures that never reached the API (render errors). */
function fallbackIncidentCode(): string {
  return crypto.randomUUID().replace(/-/g, '').slice(0, 8).toUpperCase()
}

function escapeHtml(value: string): string {
  return value.replace(
    /[&<>"']/g,
    (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[c] ?? c,
  )
}
