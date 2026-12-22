import { useId, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useGetApiCredentialsRequestsId } from '@/shared/api/generated/endpoints/credential-requests/credential-requests'
import type { CreatedLink } from '@/shared/api/generated/models'
import { Button, Checkbox, Field, Input } from '@/shared/ui/controls'
import { Alert, useToast } from '@/shared/ui/feedback'
import { IconClock, IconKey, IconRefresh, IconTrash, IconUnlock, IconX } from '@/shared/ui/icons'
import { ConfirmDialog, Dialog } from '@/shared/ui/overlays'
import { linkApi, purgeRequest } from './api'
import { errorText, fullDate, fullStamp, refreshCredentials, type Kind } from './common'
import { CopyField } from './CopyField'
import { ExpiryPicker, expiryInstant, presetForDays, type Expiry } from './ExpiryPicker'
import { useCredentialOptions } from './options'

export type LinkAction = {
  type: 'extend' | 'revoke' | 'unlock' | 'purge' | 'passcode'
  id: string
  title: string
}

export function LinkDialogs({
  kind,
  action,
  onClose,
}: {
  kind: Kind
  action: LinkAction | null
  onClose: () => void
}) {
  if (!action) {
    return null
  }
  const props = { kind, action, onClose }
  if (action.type === 'extend') {
    return <ExtendDialog key={action.id} {...props} />
  }
  if (action.type === 'passcode') {
    return <PasscodeDialog key={action.id} {...props} />
  }
  if (action.type === 'purge') {
    return <PurgeDialog key={action.id} {...props} />
  }
  return <ReasonDialog key={action.id} {...props} />
}

type Props = { kind: Kind; action: LinkAction; onClose: () => void }

function useRun(onClose: () => void) {
  const { t } = useTranslation('credentials')
  const toast = useToast()
  const [busy, setBusy] = useState(false)
  const run = async (call: () => Promise<unknown>, done: string) => {
    setBusy(true)
    try {
      await call()
      await refreshCredentials()
      toast.show({ tone: 'success', title: done })
      onClose()
    } catch (error) {
      toast.show({ tone: 'danger', title: t('actions.failed'), text: errorText(error) })
    } finally {
      setBusy(false)
    }
  }
  return { busy, run }
}

/** Revoking and unlocking: a confirmation with an optional reason for the activity log. */
function ReasonDialog({ kind, action, onClose }: Props) {
  const { t } = useTranslation('credentials')
  const [reason, setReason] = useState('')
  const { busy, run } = useRun(onClose)
  const revoke = action.type === 'revoke'
  const ns = revoke ? 'revoke' : 'unlock'
  const call = revoke ? linkApi[kind].revoke : linkApi[kind].unlock

  return (
    <ConfirmDialog
      open
      onOpenChange={(open) => !open && onClose()}
      title={t(`${ns}.title`, { title: action.title })}
      description={t(`${ns}.desc`)}
      icon={revoke ? <IconX /> : <IconUnlock />}
      iconTone={revoke ? 'danger' : 'primary'}
      cancelLabel={t('pick.cancel')}
      confirmLabel={t(`${ns}.confirm`)}
      danger={revoke}
      loading={busy}
      onConfirm={() => void run(() => call(action.id, { reason: reason.trim() || null }), t(`${ns}.done`))}
    >
      <Field label={t('revoke.reason')}>
        {({ id }) => (
          <Input
            id={id}
            maxLength={500}
            placeholder={revoke ? t('revoke.placeholder') : undefined}
            value={reason}
            onChange={(e) => setReason(e.target.value)}
          />
        )}
      </Field>
    </ConfirmDialog>
  )
}

function ExtendDialog({ kind, action, onClose }: Props) {
  const { t } = useTranslation('credentials')
  const { settings, timeZone } = useCredentialOptions()
  const [expiry, setExpiry] = useState<Expiry | null>(null)
  const { busy, run } = useRun(onClose)
  const labelId = useId()
  const value = expiry ?? presetForDays(settings?.defaultExpiryDays ?? 7)

  return (
    <Dialog
      open
      onOpenChange={(open) => !open && onClose()}
      title={t('extend.title', { title: action.title })}
      description={t('extend.desc')}
      icon={<IconClock />}
      iconTone="primary"
      footer={
        <>
          <Button variant="ghost" onClick={onClose}>
            {t('pick.cancel')}
          </Button>
          <Button
            variant="primary"
            loading={busy}
            onClick={() => {
              const at = expiryInstant(value)
              void run(
                () => linkApi[kind].extend(action.id, { expiresAt: at }),
                t('extend.done', { time: fullStamp(at, timeZone) }),
              )
            }}
          >
            {t('extend.confirm')}
          </Button>
        </>
      }
    >
      <div className="ui-field">
        <span className="ui-label" id={labelId}>
          {t('expiry.label')}
        </span>
        <ExpiryPicker
          labelledBy={labelId}
          value={value}
          onChange={setExpiry}
          maxDays={settings?.maxExpiryDays ?? 30}
          timeZone={timeZone}
        />
      </div>
    </Dialog>
  )
}

function PurgeDialog({ action, onClose }: Props) {
  const { t } = useTranslation('credentials')
  const { timeZone } = useCredentialOptions()
  const detail = useGetApiCredentialsRequestsId(action.id).data?.data.data
  const [reason, setReason] = useState('')
  const [error, setError] = useState<string>()
  const { busy, run } = useRun(onClose)

  const held = (detail?.fields ?? []).filter((f) => f.hasValue)
  const vault = held.filter((f) => f.spec?.secret).length

  return (
    <ConfirmDialog
      open
      onOpenChange={(open) => !open && onClose()}
      title={t('purge.title', { title: action.title })}
      description={t('purge.desc', {
        date: detail?.purgeAt ? fullDate(detail.purgeAt, timeZone) : '…',
      })}
      icon={<IconTrash />}
      iconTone="danger"
      cancelLabel={t('pick.cancel')}
      confirmLabel={t('purge.confirm')}
      danger
      loading={busy}
      onConfirm={() => {
        if (!reason.trim()) {
          setError(t('errors.required', { name: t('purge.reason') }))
          return
        }
        void run(() => purgeRequest(action.id, { reason: reason.trim() }), t('purge.done'))
      }}
    >
      <Field label={t('purge.reason')} required error={error}>
        {({ id, describedBy, invalid }) => (
          <Input
            id={id}
            aria-describedby={describedBy}
            invalid={invalid}
            maxLength={500}
            value={reason}
            onChange={(e) => {
              setReason(e.target.value)
              setError(undefined)
            }}
          />
        )}
      </Field>
      {detail ? (
        <p className="ui-help">{t('purge.note', { total: held.length, vault, db: held.length - vault })}</p>
      ) : null}
    </ConfirmDialog>
  )
}

/** Confirms, then shows the new passcode this one time. */
function PasscodeDialog({ kind, action, onClose }: Props) {
  const { t } = useTranslation('credentials')
  const toast = useToast()
  const [busy, setBusy] = useState(false)
  const [made, setMade] = useState<CreatedLink | null>(null)
  const [saved, setSaved] = useState(false)

  const make = async () => {
    setBusy(true)
    try {
      const result = await linkApi[kind].passcode(action.id)
      setMade(result.data.data!)
      // Not awaited: the old passcode is gone already, so the new one must show whatever happens here.
      void refreshCredentials()
    } catch (error) {
      toast.show({ tone: 'danger', title: t('actions.failed'), text: errorText(error) })
      onClose()
    } finally {
      setBusy(false)
    }
  }

  if (made) {
    return (
      <Dialog
        key="done"
        open
        onOpenChange={(open) => !open && saved && onClose()}
        title={t('passcodeReset.done')}
        description={t('passcodeReset.sameLink', { url: made.url })}
        icon={<IconKey />}
        iconTone="primary"
        footer={
          <Button variant="primary" disabled={!saved} onClick={onClose}>
            {t('created.done')}
          </Button>
        }
      >
        <div className="ui-stack">
          <CopyField
            label={t('created.newPasscode')}
            value={made.passcode ?? ''}
            copyLabel={t('created.copyPasscode')}
          />
          <Alert tone="warning" title={t('passcodeReset.onceTitle')}>
            {t('passcodeReset.onceText')}
          </Alert>
          <label className="ui-choice">
            <Checkbox checked={saved} onChange={(e) => setSaved(e.target.checked)} />
            <span className="ui-label">{t('created.saved')}</span>
          </label>
        </div>
      </Dialog>
    )
  }

  return (
    <Dialog
      key="confirm"
      open
      role="alertdialog"
      onOpenChange={(open) => !open && !busy && onClose()}
      title={t('passcodeReset.title', { title: action.title })}
      description={t('passcodeReset.desc')}
      icon={<IconRefresh />}
      iconTone="warning"
      footer={
        <>
          <Button variant="ghost" disabled={busy} onClick={onClose}>
            {t('pick.cancel')}
          </Button>
          <Button variant="primary" loading={busy} onClick={() => void make()}>
            {t('passcodeReset.confirm')}
          </Button>
        </>
      }
    >
      <ul className="ui-list">
        <li className="ui-list__item">
          <span className="ui-list__text">
            <span>{t('passcodeReset.oldStops')}</span>
            <span className="ui-list__sub">{t('passcodeReset.oldStopsSub')}</span>
          </span>
        </li>
        <li className="ui-list__item">
          <span className="ui-list__text">
            <span>{t('passcodeReset.kept')}</span>
            <span className="ui-list__sub">{t('passcodeReset.keptSub')}</span>
          </span>
        </li>
      </ul>
    </Dialog>
  )
}
