import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { CreatedLink, CredentialAuthMode } from '@/shared/api/generated/models'
import { AppLink } from '@/shared/lib/AppLink'
import { Button, Checkbox } from '@/shared/ui/controls'
import { Alert } from '@/shared/ui/feedback'
import { IconCheckCircle } from '@/shared/ui/icons'
import { Dialog } from '@/shared/ui/overlays'
import { fullStamp, type Kind } from './common'
import { CopyField } from './CopyField'

export type Created = {
  link: CreatedLink
  authMode: CredentialAuthMode
  recipientName: string
  recipientEmail: string
  maxViews: number
}

/** Shown once after creating: the link and, for passcode links, the passcode that cannot be read again. */
export function CreatedDialog({
  kind,
  created,
  timeZone,
  onDone,
}: {
  kind: Kind
  created: Created
  timeZone: string
  onDone: () => void
}) {
  const { t } = useTranslation('credentials')
  const [saved, setSaved] = useState(false)
  const { link, authMode } = created
  const passcode = link.passcode
  const time = fullStamp(link.expiresAt ?? '', timeZone)
  const locked = !!passcode && !saved

  return (
    <Dialog
      open
      onOpenChange={(open) => !open && !locked && onDone()}
      title={t(`created.${kind}`)}
      description={
        passcode
          ? t(kind === 'requests' ? 'created.passcodeIntroRequests' : 'created.passcodeIntroShares', {
              time,
              count: created.maxViews,
            })
          : t('created.sendIt')
      }
      icon={<IconCheckCircle />}
      iconTone="primary"
      footer={
        <>
          {locked ? null : (
            <AppLink to={`/admin/credentials/${kind}/${link.id}`} className="ui-btn ui-btn--secondary">
              {t('created.openDetail')}
            </AppLink>
          )}
          <Button variant="primary" disabled={locked} onClick={onDone}>
            {t('created.done')}
          </Button>
        </>
      }
    >
      <div className="ui-stack">
        <CopyField label={t('created.url')} value={link.url ?? ''} copyLabel={t('created.copy')} />
        {passcode ? (
          <>
            <CopyField label={t('created.passcode')} value={passcode} copyLabel={t('created.copyPasscode')} />
            <Alert tone="warning" title={t('created.onceTitle')}>
              {t('created.onceText')}
            </Alert>
            <label className="ui-choice">
              <Checkbox checked={saved} onChange={(e) => setSaved(e.target.checked)} />
              <span className="ui-label">{t('created.saved')}</span>
            </label>
          </>
        ) : (
          <>
            <dl className="ui-dl">
              <dt>{t('created.to')}</dt>
              <dd>{[created.recipientName, created.recipientEmail].filter(Boolean).join(' · ')}</dd>
              <dt>{t('created.auth')}</dt>
              <dd>{t(`authTitle.${authMode}`)}</dd>
              <dt>{t('created.expires')}</dt>
              <dd>{time}</dd>
              <dt>{t(kind === 'requests' ? 'created.sends' : 'created.views')}</dt>
              <dd>
                {kind === 'requests' || created.maxViews === 1
                  ? t('created.once')
                  : t('created.times', { count: created.maxViews })}
              </dd>
            </dl>
            <Alert tone="info">
              {authMode === 'Otp'
                ? t('created.otpNote', { email: created.recipientEmail })
                : t('created.noneNote')}
            </Alert>
          </>
        )}
      </div>
    </Dialog>
  )
}
