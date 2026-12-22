import { useNavigate, useParams } from '@tanstack/react-router'
import type { TFunction } from 'i18next'
import { useEffect, useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { useDetailCrumb } from '@/app/detailCrumb'
import { useGetApiCredentialsRequestsId } from '@/shared/api/generated/endpoints/credential-requests/credential-requests'
import { useGetApiCredentialsSharesId } from '@/shared/api/generated/endpoints/credential-shares/credential-shares'
import type { LinkDetail, LinkEventDto, LinkFieldDto, RevealedValue } from '@/shared/api/generated/models'
import { hasPermission, useAuth } from '@/shared/auth/authStore'
import { AppLink } from '@/shared/lib/AppLink'
import { useRecordWatch } from '@/shared/realtime/useRecordSync'
import { Badge, Button, Skeleton } from '@/shared/ui/controls'
import { Table, TableWrap, Th } from '@/shared/ui/data'
import { EmptyState, useToast } from '@/shared/ui/feedback'
import {
  IconClock,
  IconCopy,
  IconDownload,
  IconEdit,
  IconEye,
  IconEyeOff,
  IconKey,
  IconLock,
  IconMail,
  IconMore,
  IconOpen,
  IconRefresh,
  IconSearchOff,
  IconSend,
  IconShield,
  IconTrash,
  IconUnlock,
  IconX,
} from '@/shared/ui/icons'
import { Card, Page } from '@/shared/ui/layout'
import { Menu } from '@/shared/ui/overlays'
import { linkApi } from './api'
import { BackHead } from './BackHead'
import {
  copyText,
  errorText,
  fileSizeText,
  fullDate,
  fullStamp,
  isLive,
  refreshCredentials,
  relativeStamp,
  shortStamp,
  StatusBadge,
  type Kind,
} from './common'
import { keyInfoText, shortFingerprint } from './keys'
import { isDecimal, withComma } from './valueRules'
import { LinkDialogs, type LinkAction } from './LinkDialogs'
import { LinkMenuItems, useCopyLink } from './linkMenu'
import { Meter } from './Meter'
import { useCredentialOptions } from './options'
import { RevealDialog } from './RevealDialog'

export function RequestDetailPage() {
  return <Loader kind="requests" key="requests" />
}

export function ShareDetailPage() {
  return <Loader kind="shares" key="shares" />
}

function Loader({ kind }: { kind: Kind }) {
  const { t } = useTranslation('credentials')
  const { linkId } = useParams({ strict: false }) as { linkId: string }
  const request = useGetApiCredentialsRequestsId(linkId, { query: { enabled: kind === 'requests' } })
  const share = useGetApiCredentialsSharesId(linkId, { query: { enabled: kind === 'shares' } })
  const query = kind === 'requests' ? request : share
  const link = query.data?.data.data

  useRecordWatch('credentialLink', linkId, () => void refreshCredentials())

  if (query.isError) {
    return (
      <Page>
        <EmptyState icon={<IconSearchOff />} title={t('detail.notFound')} text={t('detail.notFoundText')} />
      </Page>
    )
  }
  if (!link) {
    return (
      <Page>
        <Skeleton />
      </Page>
    )
  }
  return <Detail key={link.id} kind={kind} link={link} />
}

function Detail({ kind, link }: { kind: Kind; link: LinkDetail }) {
  const { t } = useTranslation('credentials')
  const me = useAuth().me
  const navigate = useNavigate()
  const { settings, timeZone } = useCredentialOptions()
  const copyLink = useCopyLink(kind)
  const [action, setAction] = useState<LinkAction | null>(null)
  const requests = kind === 'requests'
  const list = `/admin/credentials/${kind}`
  const id = link.id ?? ''
  const title = link.title ?? ''
  const status = link.status ?? ''
  const live = isLive(status)

  useDetailCrumb(title, list, t(`list.${kind}.title`))

  const act = (type: LinkAction['type']) => setAction({ type, id, title })

  const meta = [
    t('detail.createdBy', {
      name: link.createdByName,
      time: relativeStamp(link.createdAt ?? '', t, timeZone),
    }),
    t(`authTitle.${link.authMode ?? 'None'}`),
    link.submittedAt
      ? t('detail.receivedAt', { time: relativeStamp(link.submittedAt, t, timeZone) })
      : link.revokedAt
        ? t('detail.revokedAt', { time: relativeStamp(link.revokedAt, t, timeZone) })
        : t('detail.expiresAt', { time: shortStamp(link.expiresAt ?? '', timeZone) }) +
          (live ? daysLeft(link.expiresAt ?? '', t) : ''),
  ].join(' · ')

  const more = (
    <Menu
      wide
      label={t('detail.more')}
      trigger={
        <Button variant="secondary" icon aria-label={t('detail.more')}>
          <IconMore />
        </Button>
      }
    >
      <LinkMenuItems kind={kind} link={link} onAction={setAction} />
    </Menu>
  )

  const actions = !link.canManage ? null : live ? (
    <>
      {status === 'locked' ? (
        <Button variant="secondary" onClick={() => act('unlock')}>
          <IconUnlock />
          {t('actions.unlockButton')}
        </Button>
      ) : (
        <>
          <Button variant="secondary" onClick={() => void copyLink(id)}>
            <IconCopy />
            {t('actions.copyLink')}
          </Button>
          <Button variant="secondary" onClick={() => act('extend')}>
            <IconClock />
            {t('actions.extendButton')}
          </Button>
        </>
      )}
      <Button variant="secondary" onClick={() => act('revoke')}>
        {requests ? t('actions.revokeButton') : t('actions.revokeNowButton')}
      </Button>
    </>
  ) : (
    <>
      <Button
        variant="secondary"
        onClick={() => void navigate({ to: `${list}/new`, search: { from: id } as never })}
      >
        <IconSend />
        {requests ? t('actions.askAgain') : t('actions.sendAgain')}
      </Button>
      {status === 'received' ? more : null}
    </>
  )

  const access = live ? (
    <AccessCard
      kind={kind}
      link={link}
      timeZone={timeZone}
      lockAfter={settings?.lockAfter}
      onNewPasscode={() => act('passcode')}
    />
  ) : null

  return (
    <Page split>
      <BackHead to={list} label={t(requests ? 'detail.backRequests' : 'detail.backShares')} actions={actions}>
        <div className="ui-title-row">
          <h1 className="ui-page-title">{title}</h1>
          <StatusBadge status={status} kind={kind} t={t} />
        </div>
        <p className="ui-page-desc">
          {t('detail.sentTo', { name: link.recipientName, email: link.recipientEmail })}
        </p>
        <p className="ui-meta">{meta}</p>
      </BackHead>

      <div className="ui-tpl ui-tpl--html">
        <div className="ui-tpl__main">
          {requests ? (
            <RequestContent
              link={link}
              timeZone={timeZone}
              retention={settings?.retentionDays}
              access={access}
            />
          ) : (
            <ShareContent link={link} timeZone={timeZone} access={access} />
          )}
        </div>
        <aside className="ui-tpl__aside">
          <Activity link={link} timeZone={timeZone} audit={hasPermission(me, 'audit.view')} />
        </aside>
      </div>

      <LinkDialogs kind={kind} action={action} onClose={() => setAction(null)} />
    </Page>
  )
}

function wholeDaysLeft(expiresAt: string): number {
  return Math.floor((Date.parse(expiresAt) - Date.now()) / 86_400_000)
}

function daysLeft(expiresAt: string, t: TFunction): string {
  const days = wholeDaysLeft(expiresAt)
  return days >= 1 ? ` (${t('time.daysLeft', { count: days })})` : ''
}

function RequestContent({
  link,
  timeZone,
  retention,
  access,
}: {
  link: LinkDetail
  timeZone: string
  retention: number | undefined
  access: ReactNode
}) {
  const { t } = useTranslation('credentials')
  const me = useAuth().me
  const expires = shortStamp(link.expiresAt ?? '', timeZone)

  if (link.submittedAt) {
    return (
      <Card
        title={t('detail.received')}
        desc={t('detail.receivedDesc')}
        footer={
          link.contentDeletedAt ? (
            <span className="ui-meta">
              {t('detail.purgedText', { time: fullStamp(link.contentDeletedAt, timeZone) })}
            </span>
          ) : link.purgeAt ? (
            <span className="ui-meta">
              {t('detail.purgeFoot', { days: retention, date: fullDate(link.purgeAt, timeZone) })}
              {hasPermission(me, 'credential_settings.manage') ? (
                <>
                  {' · '}
                  <AppLink to="/admin/credentials/settings" className="ui-link">
                    {t('detail.changeInSettings')}
                  </AppLink>
                </>
              ) : null}
            </span>
          ) : undefined
        }
      >
        <Values kind="requests" link={link} />
      </Card>
    )
  }

  return (
    <div className="ui-stack">
      <Card title={t('detail.received')}>
        <EmptyState
          icon={<IconMail />}
          title={t('detail.notSent')}
          text={
            !isLive(link.status ?? '')
              ? t('detail.closedText')
              : link.firstOpenedAt
                ? t('detail.openedText', {
                    opened: relativeStamp(link.firstOpenedAt, t, timeZone),
                    time: expires,
                  })
                : t('detail.notOpenedText', { time: expires })
          }
        />
      </Card>
      {access}
      <Card title={t('detail.requested')} desc={t('detail.requestedDesc')}>
        <ul className="ui-list">
          {(link.fields ?? []).map((field) => (
            <li key={field.id} className="ui-list__item">
              <span className="ui-list__text">
                <span>{field.spec?.label}</span>
              </span>
              <Badge>{t(`types.${field.spec?.type ?? 'Text'}`)}</Badge>
              {field.spec?.secret ? (
                <Badge tone="outline" small>
                  {t('builder.keyVault')}
                </Badge>
              ) : null}
            </li>
          ))}
        </ul>
      </Card>
    </div>
  )
}

function ShareContent({ link, timeZone, access }: { link: LinkDetail; timeZone: string; access: ReactNode }) {
  const { t } = useTranslation('credentials')
  const used = link.viewsUsed ?? 0
  const max = link.maxViews || 1
  const views = link.views ?? []
  return (
    <div className="ui-stack">
      <Card title={t('detail.views')} desc={t('detail.viewsDesc')}>
        <div className="ui-stack">
          <div className="ui-cell-meter">
            <strong>
              {used}/{max}
            </strong>{' '}
            {t('detail.viewsUsed')}
            <Meter used={used} max={max} />
          </div>
          {views.length === 0 ? (
            <p className="ui-meta">{t('detail.noViews')}</p>
          ) : (
            <TableWrap>
              <Table compact>
                <thead>
                  <tr>
                    <Th width={12}>{t('detail.viewNo')}</Th>
                    <Th width={30}>{t('detail.viewAt')}</Th>
                    <Th width={26}>{t('detail.ip')}</Th>
                    <Th width={32}>{t('detail.device')}</Th>
                  </tr>
                </thead>
                <tbody>
                  {views.map((view) => (
                    <tr key={view.number}>
                      <td>{view.number}</td>
                      <td>{relativeStamp(view.at ?? '', t, timeZone, true)}</td>
                      <td className="ui-mono">{view.ipAddress}</td>
                      <td>{view.device?.replace(', ', ' · ')}</td>
                    </tr>
                  ))}
                </tbody>
              </Table>
            </TableWrap>
          )}
        </div>
      </Card>
      {access}
      <Card
        title={t('detail.content')}
        desc={t(link.contentDeleted ? 'detail.contentGone' : 'detail.contentDesc')}
      >
        <Values kind="shares" link={link} />
      </Card>
    </div>
  )
}

/** How the partner gets in, shown while the link is open. */
function AccessCard({
  kind,
  link,
  timeZone,
  lockAfter,
  onNewPasscode,
}: {
  kind: Kind
  link: LinkDetail
  timeZone: string
  lockAfter: number | undefined
  onNewPasscode: () => void
}) {
  const { t } = useTranslation('credentials')
  const mode = link.authMode ?? 'None'
  const expires = link.expiresAt ?? ''
  const days = wholeDaysLeft(expires)
  return (
    <Card title={t('detail.access')}>
      <dl className="ui-dl">
        <dt>{t('create.authTitle')}</dt>
        <dd>
          {t(`authTitle.${mode}`)}
          {mode === 'Passcode' ? (
            <>
              <span className="ui-muted">· {t('detail.passcodeHidden')}</span>
              {link.canManage ? (
                <Button variant="ghost" size="sm" onClick={onNewPasscode}>
                  <IconRefresh />
                  {t('detail.newPasscode')}
                </Button>
              ) : null}
            </>
          ) : null}
        </dd>
        <dt>{t('expiry.label')}</dt>
        <dd>
          {fullStamp(expires, timeZone)}
          {days >= 1 ? <span className="ui-muted">· {t('time.daysLeft', { count: days })}</span> : null}
        </dd>
        <dt>{t(kind === 'requests' ? 'detail.sendsUsed' : 'detail.viewCount')}</dt>
        <dd>{kind === 'requests' ? '0/1' : `${link.viewsUsed ?? 0}/${link.maxViews || 1}`}</dd>
        {mode !== 'None' && lockAfter ? (
          <>
            <dt>{t('detail.wrongCodes')}</dt>
            <dd>{t('detail.wrongCodesValue', { used: link.failedAttempts ?? 0, max: lockAfter })}</dd>
          </>
        ) : null}
      </dl>
    </Card>
  )
}

/** What the link holds. Secrets stay hidden until the viewer verifies, and hide again after a while. */
function Values({ kind, link }: { kind: Kind; link: LinkDetail }) {
  return (
    <dl className="ui-dl">
      {(link.fields ?? []).map((field) => (
        <ValueRow key={field.id} kind={kind} link={link} field={field} />
      ))}
    </dl>
  )
}

function download(value: RevealedValue) {
  const bytes = Uint8Array.from(atob(value.fileBase64 ?? ''), (c) => c.charCodeAt(0))
  const url = URL.createObjectURL(new Blob([bytes], { type: 'application/octet-stream' }))
  const anchor = document.createElement('a')
  anchor.href = url
  anchor.download = value.fileName ?? 'file'
  anchor.click()
  URL.revokeObjectURL(url)
}

function ValueRow({ kind, link, field }: { kind: Kind; link: LinkDetail; field: LinkFieldDto }) {
  const { t } = useTranslation('credentials')
  const toast = useToast()
  const { settings } = useCredentialOptions()
  const [asking, setAsking] = useState(false)
  const [revealed, setRevealed] = useState<string | null>(null)
  const [passphrase, setPassphrase] = useState<string | null>(null)
  const [left, setLeft] = useState(0)
  const [showKey, setShowKey] = useState(false)
  const spec = field.spec ?? {}
  const label = spec.label ?? ''
  const linkId = link.id ?? ''
  const fieldId = field.id ?? ''
  const file = spec.type === 'File'
  const present = !!field.hasValue && !link.contentDeleted

  useEffect(() => {
    if (left <= 0) {
      return undefined
    }
    const timer = window.setTimeout(() => {
      setLeft(left - 1)
      if (left === 1) {
        setRevealed(null)
        setPassphrase(null)
      }
    }, 1000)
    return () => window.clearTimeout(timer)
  }, [left])

  const hide = () => {
    setRevealed(null)
    setPassphrase(null)
    setLeft(0)
  }

  const copy = async () => {
    if (spec.secret) {
      try {
        // Recorded as a copy in the activity of the link.
        await linkApi[kind].reveal(linkId, fieldId, { copy: true })
      } catch (error) {
        toast.show({ tone: 'danger', title: t('actions.copyFailed'), text: errorText(error) })
        return
      }
    }
    await copyText((spec.secret ? revealed : field.value) ?? '', toast, t)
  }

  const fetchFile = async () => {
    try {
      const result = await linkApi[kind].reveal(linkId, fieldId, { copy: false })
      download(result.data.data!)
    } catch (error) {
      toast.show({ tone: 'danger', title: t('actions.failed'), text: errorText(error) })
    }
  }

  const copyButton = (
    <Button
      variant="ghost"
      size="sm"
      icon
      aria-label={t('detail.copyValue', { name: label })}
      onClick={() => void copy()}
    >
      <IconCopy />
    </Button>
  )
  const vault = (
    <Badge tone="outline" small>
      {t('builder.keyVault')}
    </Badge>
  )

  const content = () => {
    if (!present) {
      return field.hasValue ? (
        <span className="ui-muted">{t('detail.purged')}</span>
      ) : kind === 'requests' ? (
        <span className="ui-muted">{t('detail.notProvided')}</span>
      ) : (
        <span className="ui-muted">—</span>
      )
    }
    if (file) {
      return (
        <>
          <span className="ui-mono">
            {field.fileName} · {fileSizeText(field.fileSize ?? 0)}
          </span>
          {!spec.secret || link.canReveal ? (
            <Button
              variant="ghost"
              size="sm"
              onClick={() => (spec.secret ? setAsking(true) : void fetchFile())}
            >
              <IconDownload />
              {t('detail.download')}
            </Button>
          ) : null}
          {spec.secret ? vault : null}
        </>
      )
    }
    if (spec.secret) {
      return (
        <>
          {revealed === null ? (
            <>
              <span className="ui-mono">
                {field.keyInfo && field.fingerprint
                  ? keyInfoText({ info: field.keyInfo, fingerprint: field.fingerprint })
                  : '••••••••••••••••'}
              </span>
              {link.canReveal ? (
                <Button variant="ghost" size="sm" onClick={() => setAsking(true)}>
                  <IconEye />
                  {t('detail.reveal')}
                </Button>
              ) : null}
              {vault}
            </>
          ) : (
            <>
              <span className="ui-mono ui-dl__pre">{isDecimal(spec) ? withComma(revealed) : revealed}</span>
              {copyButton}
              {passphrase ? (
                <>
                  <span className="ui-muted">{t('value.passphrase')}:</span>
                  <span className="ui-mono">{passphrase}</span>
                  <Button
                    variant="ghost"
                    size="sm"
                    icon
                    aria-label={t('detail.copyValue', { name: t('value.passphrase') })}
                    onClick={() => void copyText(passphrase, toast, t)}
                  >
                    <IconCopy />
                  </Button>
                </>
              ) : null}
              <Button variant="ghost" size="sm" onClick={hide}>
                <IconEyeOff />
                {t('detail.hide')}
              </Button>
              <Badge tone="warning" small>
                {t('reveal.hidesIn', { seconds: left })}
              </Badge>
            </>
          )}
        </>
      )
    }
    if (spec.type === 'PublicKey' && field.fingerprint) {
      return (
        <>
          <span className="ui-mono ui-dl__pre">
            {showKey ? field.value : shortFingerprint(field.fingerprint)}
          </span>
          {showKey ? copyButton : <Badge small>{field.keyInfo}</Badge>}
          <Button variant="ghost" size="sm" onClick={() => setShowKey((v) => !v)}>
            {showKey ? t('detail.hide') : t('detail.showKey')}
          </Button>
        </>
      )
    }
    if (spec.type === 'Choice') {
      return <>{field.value}</>
    }
    return (
      <>
        <span className="ui-mono ui-dl__pre">
          {spec.type === 'Multiline'
            ? field.value?.split(/\r?\n/).join(', ')
            : isDecimal(spec)
              ? withComma(field.value ?? '')
              : field.value}
        </span>
        {kind === 'requests' && spec.type !== 'Multiline' ? copyButton : null}
      </>
    )
  }

  return (
    <>
      <dt>{label}</dt>
      <dd>
        {content()}
        {asking ? (
          <RevealDialog
            kind={kind}
            linkId={linkId}
            fieldId={fieldId}
            name={label}
            seconds={settings?.revealSeconds ?? 30}
            onClose={() => setAsking(false)}
            onRevealed={(value) => {
              setAsking(false)
              if (value.fileBase64) {
                download(value)
                return
              }
              setRevealed(value.value ?? '')
              setPassphrase(value.passphrase ?? null)
              setLeft(value.seconds ?? settings?.revealSeconds ?? 30)
            }}
          />
        ) : null}
      </dd>
    </>
  )
}

const EVENT_ICONS: Record<string, typeof IconClock> = {
  created: IconEdit,
  opened: IconOpen,
  code_sent: IconMail,
  code_resent: IconMail,
  code_accepted: IconShield,
  code_rejected: IconX,
  locked: IconLock,
  unlocked: IconUnlock,
  submitted: IconSend,
  viewed: IconEye,
  revealed: IconEye,
  copied: IconCopy,
  downloaded: IconDownload,
  extended: IconClock,
  revoked: IconX,
  purged: IconTrash,
  content_deleted: IconTrash,
  new_passcode: IconKey,
}

function eventText(event: LinkEventDto, link: LinkDetail, t: TFunction, timeZone: string): string {
  const args = (event.args ?? {}) as Record<string, string>
  const type = event.type ?? ''
  let key = type
  if (type === 'opened' && event.at === link.firstOpenedAt) {
    key = 'openedFirst'
  } else if (type === 'code_accepted' && link.authMode === 'Passcode') {
    key = 'passcode_accepted'
  }
  const text = t(`events.${key}`, {
    ...args,
    actor: event.actorName ?? '',
    time: type === 'extended' && args.expiresAt ? fullStamp(args.expiresAt, timeZone) : '',
  })
  return args.reason ? `${text} · ${t('events.reason', { reason: args.reason })}` : text
}

function Activity({ link, timeZone, audit }: { link: LinkDetail; timeZone: string; audit: boolean }) {
  const { t } = useTranslation('credentials')
  return (
    <div className="ui-card">
      <div className="ui-card__header">
        <div>
          <h2 className="ui-card__title">{t('detail.activity')}</h2>
        </div>
      </div>
      <div className="ui-card__body ui-card__body--scroll" tabIndex={0}>
        <ul className="ui-list">
          {(link.events ?? []).map((event) => {
            const Icon = EVENT_ICONS[event.type ?? ''] ?? IconClock
            return (
              <li key={event.id} className="ui-list__item">
                <Icon />
                <span className="ui-list__text">
                  <span>{eventText(event, link, t, timeZone)}</span>
                  <span className="ui-list__sub">
                    {[relativeStamp(event.at ?? '', t, timeZone, true), event.ipAddress, event.device]
                      .filter(Boolean)
                      .join(' · ')}
                  </span>
                </span>
              </li>
            )
          })}
        </ul>
      </div>
      {audit ? (
        <div className="ui-card__footer">
          <AppLink to="/admin/audit" className="ui-link">
            {t('detail.allInAudit')}
          </AppLink>
        </div>
      ) : null}
    </div>
  )
}
