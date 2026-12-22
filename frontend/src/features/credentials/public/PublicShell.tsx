import type { TFunction } from 'i18next'
import { useEffect, useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import type { PublicLink } from '@/shared/api/generated/models'
import { useBrand } from '@/shared/lib/useBrand'
import { Avatar, initialsOf, toneFor } from '@/shared/ui/controls'
import { ThemeToggleButton } from '@/shared/ui/domain'
import { LanguageSwitch } from '@/shared/ui/ErrorScreens'
import { IconClock, IconEye, IconLock, IconShield } from '@/shared/ui/icons'
import { Brand } from '@/shared/ui/layout'
import { fullStamp } from '../common'

/** What the brand panel may say about the link; absent on pages that must not reveal anything about it. */
export type PanelLink = {
  link: PublicLink
  timeZone: string
  /** Views still open after this one; only set while the content is on screen. */
  viewsAfter?: number
}

/** Split layout of the partner pages: brand panel on the left (hidden on narrow screens), card on the right. */
export function PublicShell({
  company,
  panel,
  support,
  children,
}: {
  company: string
  panel?: PanelLink
  support?: boolean
  children: ReactNode
}) {
  const { t } = useTranslation('credentials')
  const brand = useBrand()
  return (
    <div className="ui-auth-split">
      <aside className="kt dark ui-auth-split__brand">
        <Brand plain large name={company} mark={brand.mark} logo={brand.logo} sub={t('public.brandSub')} />
        {panel ? <LinkPanel company={company} {...panel} /> : <GenericPanel company={company} />}
      </aside>
      <main className="ui-auth-split__main" id="main">
        <div className="ui-auth__top">
          <LanguageSwitch />
          <ThemeToggleButton soft />
        </div>
        <div className="ui-auth-split__form ui-auth-split__form--wide">{children}</div>
        <p className="ui-auth__foot ui-meta">
          {t(support ? 'public.footer' : 'public.footerShort', { company })}
        </p>
      </main>
    </div>
  )
}

function Tile({ mark, title, sub }: { mark: ReactNode; title: string; sub: string }) {
  return (
    <div className="ui-auth-split__tile">
      {mark}
      <span className="ui-device__text">
        <span className="ui-device__title">{title}</span>
        <span className="ui-device__sub">{sub}</span>
      </span>
    </div>
  )
}

const tileIcon = (icon: ReactNode) => <span className="ui-device__icon">{icon}</span>

function CommonTiles() {
  const { t } = useTranslation('credentials')
  return (
    <>
      <Tile
        mark={tileIcon(<IconLock />)}
        title={t('public.tiles.encrypted')}
        sub={t('public.tiles.encryptedSub')}
      />
      <Tile
        mark={tileIcon(<IconShield />)}
        title={t('public.tiles.access')}
        sub={t('public.tiles.accessSub')}
      />
    </>
  )
}

function Status({ children }: { children?: ReactNode }) {
  const { t } = useTranslation('credentials')
  return (
    <div className="ui-auth-split__status">
      <span>
        <span className="ui-dot ui-dot--success" />
        {t('public.secured')}
      </span>
      {children ? <span>{children}</span> : null}
    </div>
  )
}

function GenericPanel({ company }: { company: string }) {
  const { t } = useTranslation('credentials')
  return (
    <>
      <div className="ui-auth-split__greet">
        <h2 className="ui-auth-split__title">{t('public.headGeneric', { company })}</h2>
      </div>
      <div className="ui-auth-split__tiles">
        <CommonTiles />
        <Tile
          mark={tileIcon(<IconClock />)}
          title={t('public.tiles.expiring')}
          sub={t('public.tiles.expiringSub')}
        />
      </div>
      <Status />
    </>
  )
}

function LinkPanel({ company, link, timeZone, viewsAfter }: PanelLink & { company: string }) {
  const { t } = useTranslation('credentials')
  const [now, setNow] = useState(() => Date.now())
  useEffect(() => {
    const timer = window.setInterval(() => setNow(Date.now()), 60_000)
    return () => window.clearInterval(timer)
  }, [])

  const share = link.kind === 'Share'
  const partner = link.recipientName ?? ''
  const creator = link.creatorName ?? ''
  const department = link.creatorDepartment
  const expires = link.expiresAt ? t('public.expires', { time: fullStamp(link.expiresAt, timeZone) }) : ''
  const views = viewsAfter ?? link.viewsLeft ?? 0
  const left = share
    ? views > 0
      ? t('public.viewsLeft', { count: views })
      : t('public.lastView')
    : link.expiresAt
      ? timeLeft(Date.parse(link.expiresAt) - now, t)
      : ''

  return (
    <>
      <div className="ui-auth-split__greet">
        <span className="ui-auth-split__date">
          {t(share ? 'public.dateShare' : 'public.dateRequest', { partner })}
        </span>
        <h2 className="ui-auth-split__title">
          {t(share ? 'public.headShare' : 'public.headRequest', { company, partner })}
        </h2>
      </div>
      <div className="ui-auth-split__tiles">
        <Tile
          mark={<Avatar initials={initialsOf(creator)} tone={toneFor(creator)} />}
          title={t(share ? 'public.askShare' : 'public.askRequest', {
            name: creator,
            count: link.fieldCount,
          })}
          sub={department ? `${department} · ${company}` : company}
        />
        <CommonTiles />
        {share ? (
          <Tile
            mark={tileIcon(<IconEye />)}
            title={t('public.tiles.views')}
            sub={t('public.tiles.viewsSub')}
          />
        ) : (
          <Tile mark={tileIcon(<IconClock />)} title={t('public.tiles.once')} sub={expires} />
        )}
      </div>
      <Status>{[expires, left].filter(Boolean).join(' · ')}</Status>
    </>
  )
}

/** "6 ngày 23 giờ"; minutes only in the last hour. */
function timeLeft(milliseconds: number, t: TFunction<'credentials'>): string {
  const minutes = Math.floor(milliseconds / 60_000)
  if (minutes <= 0) {
    return ''
  }
  const days = Math.floor(minutes / 1440)
  const hours = Math.floor((minutes % 1440) / 60)
  const parts: string[] = []
  if (days > 0) {
    parts.push(t('public.days', { count: days }))
  }
  if (hours > 0) {
    parts.push(t('public.hours', { count: hours }))
  }
  if (parts.length === 0) {
    parts.push(t('public.minutes', { count: minutes }))
  }
  return t('public.timeLeft', { time: parts.join(' ') })
}
