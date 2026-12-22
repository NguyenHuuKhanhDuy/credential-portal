import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import { postApiUsersLock } from '@/shared/api/generated/endpoints/users/users'
import { errorText } from '@/shared/i18n'
import { Button, Textarea } from '@/shared/ui/controls'
import { Alert, useToast } from '@/shared/ui/feedback'
import { IconLock, IconWarning } from '@/shared/ui/icons'
import { Dialog } from '@/shared/ui/overlays'
import type { BulkSkipped } from './BulkRoleDialog'

export type LockTarget = {
  ids: string[]
  /** Set when exactly one person is being locked. */
  name?: string
  /** Departments the person leads; shown as a warning. */
  headOf?: string[]
  /** Several people: those the dialog will not lock, with the reason, and how many were selected. */
  skipped?: BulkSkipped[]
  total?: number
  /** Names of the people that will be locked. */
  names?: string[]
}

export type LockResult = { locked: number; skipped: BulkSkipped[] }

function firstName(name: string): string {
  const parts = name.trim().split(/\s+/)
  return parts[parts.length - 1] ?? name
}

/** Locking needs a written reason, which is stored with the account and audited. */
export function LockDialog({
  target,
  onClose,
  onDone,
}: {
  target: LockTarget | null
  onClose: () => void
  onDone: (result: LockResult) => Promise<void>
}) {
  const { t } = useTranslation('admin')
  const toast = useToast()
  const [reason, setReason] = useState('')
  const [touched, setTouched] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const single = target?.name ? target.name : null
  const first = single ? firstName(single) : ''
  const missing = touched && reason.trim().length === 0
  const skippedList = target?.skipped ?? []
  // The short list (name · reason) is drawn when someone is out of the caller's reach.
  const beyondList = skippedList.some((item) => item.beyond)

  const close = () => {
    setReason('')
    setTouched(false)
    setError(null)
    onClose()
  }

  const submit = async () => {
    if (!target) {
      return
    }
    if (reason.trim().length === 0) {
      setTouched(true)
      return
    }
    setBusy(true)
    setError(null)
    try {
      const res = await postApiUsersLock({ userIds: target.ids, locked: true, reason: reason.trim() })
      // The server has the last word: someone may have gained a role since the list was loaded.
      const refused = (res.data.data?.skipped ?? []).map((item) => ({
        id: item.id ?? '',
        name: item.fullName ?? '',
        reason: t('grants.lockResultBeyond'),
        beyond: item.reason === 'beyond',
      }))
      const skipped = [...(target.skipped ?? []), ...refused]
      const locked = res.data.data?.changed ?? target.ids.length
      if (skipped.length === 0) {
        toast.show({ tone: 'success', title: t('users.lockToast', { count: locked }) })
      }
      close()
      await onDone({ locked, skipped })
    } catch (e) {
      setError(e instanceof ApiError ? errorText(e.code, e.message) : errorText('NETWORK'))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Dialog
      open={!!target}
      onOpenChange={(open) => {
        if (!open) {
          close()
        }
      }}
      icon={<IconLock />}
      iconTone="warning"
      title={
        single
          ? t('users.lockDialog.title', { name: single })
          : skippedList.length > 0
            ? t('users.lockDialog.titlePartial', {
                count: target?.ids.length ?? 0,
                total: target?.total ?? 0,
              })
            : t('users.lockDialog.titleMany', { count: target?.ids.length ?? 0 })
      }
      description={
        single
          ? t('users.lockDialog.desc', { first })
          : target?.names && target.names.length > 0
            ? t('users.lockDialog.descNames', { names: target.names.join(', ') })
            : t('users.lockDialog.descMany')
      }
      footer={
        <>
          <Button variant="secondary" onClick={close}>
            {t('users.lockDialog.cancel')}
          </Button>
          <Button
            variant="danger"
            loading={busy}
            disabled={!target || target.ids.length === 0}
            onClick={() => void submit()}
          >
            {single || !target
              ? t('users.lockDialog.submit')
              : t('users.lockDialog.submitCount', { count: target.ids.length })}
          </Button>
        </>
      }
    >
      {error ? <Alert tone="danger">{error}</Alert> : null}
      <div className="ui-field">
        <label className="ui-label" htmlFor="lock-reason">
          {t('users.lockDialog.reason')}
          <span className="ui-label__req" aria-hidden="true">
            *
          </span>
        </label>
        <Textarea
          id="lock-reason"
          rows={2}
          invalid={missing}
          maxLength={500}
          value={reason}
          onChange={(e) => setReason(e.target.value)}
          aria-describedby="lock-reason-help"
        />
        <span
          id="lock-reason-help"
          className={missing ? 'ui-help ui-help--error' : 'ui-help'}
          role={missing ? 'alert' : undefined}
        >
          {missing ? t('users.lockDialog.reasonRequired') : t('users.lockDialog.reasonHelp')}
        </span>
      </div>
      {beyondList ? (
        <div className="ui-stack ui-stack--sm">
          <span className="ui-label">{t('grants.lockSkipTitle', { count: skippedList.length })}</span>
          <ul className="ui-dialog__changes">
            {skippedList.map((item) => (
              <li key={item.id}>
                {item.name} <span>· {item.beyond ? item.reason : (item.resultReason ?? item.reason)}</span>
              </li>
            ))}
          </ul>
          <span className="ui-help">{t('grants.lockSkipHelp')}</span>
        </div>
      ) : skippedList.length > 0 ? (
        <Alert tone="warning" icon={<IconWarning />}>
          {skippedList.map((item) => (
            <span key={item.id}>
              <strong>{item.name}</strong> {item.reason}{' '}
            </span>
          ))}
        </Alert>
      ) : null}
      {single && target?.headOf && target.headOf.length > 0 ? (
        <Alert
          tone="warning"
          icon={<IconWarning />}
          title={t('users.lockDialog.headTitle', { first, department: target.headOf.join(', ') })}
        >
          {t('users.lockDialog.headText', { first })}
        </Alert>
      ) : null}
    </Dialog>
  )
}
