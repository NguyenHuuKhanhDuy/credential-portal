import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import { postMePassword } from '@/shared/api/generated/endpoints/me/me'
import { useAuth } from '@/shared/auth/authStore'
import { errorText } from '@/shared/i18n'
import { checkPassword } from '@/shared/lib/passwordRules'
import { Checklist } from '@/shared/ui/admin'
import { Button, PasswordInput } from '@/shared/ui/controls'
import { Alert, useToast } from '@/shared/ui/feedback'
import { IconLock } from '@/shared/ui/icons'
import { Dialog } from '@/shared/ui/overlays'

export function ChangePasswordDialog({ open, onClose }: { open: boolean; onClose: () => void }) {
  const { t } = useTranslation('staff')
  const { me } = useAuth()
  const toast = useToast()
  const [current, setCurrent] = useState('')
  const [next, setNext] = useState('')
  const [confirm, setConfirm] = useState('')
  const [currentError, setCurrentError] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const check = checkPassword(next, me?.email ?? '', me?.fullName ?? '')
  const valid = check.rules.length && check.rules.mixed && check.rules.personal
  const mismatch = confirm.length > 0 && confirm !== next
  const labels = { showLabel: t('passwordDialog.show'), hideLabel: t('passwordDialog.hide') }

  const close = () => {
    setCurrent('')
    setNext('')
    setConfirm('')
    setCurrentError(null)
    setError(null)
    onClose()
  }

  const submit = async () => {
    setBusy(true)
    setCurrentError(null)
    setError(null)
    try {
      await postMePassword({ currentPassword: current, newPassword: next, signOutOthers: true })
      toast.show({ tone: 'success', title: t('passwordDialog.done') })
      close()
    } catch (e) {
      const message = e instanceof ApiError ? errorText(e.code, e.message) : errorText('NETWORK')
      if (e instanceof ApiError && e.code === 'AUTH_PASSWORD_INCORRECT') {
        setCurrentError(message)
      } else {
        setError(message)
      }
    } finally {
      setBusy(false)
    }
  }

  return (
    <Dialog
      open={open}
      onOpenChange={(value) => {
        if (!value) {
          close()
        }
      }}
      title={t('passwordDialog.title')}
      description={t('passwordDialog.desc')}
      icon={<IconLock />}
      iconTone="primary"
      footer={
        <>
          <Button variant="secondary" onClick={close}>
            {t('passwordDialog.cancel')}
          </Button>
          <Button
            variant="primary"
            loading={busy}
            disabled={!current || !valid || !next || confirm !== next}
            onClick={() => void submit()}
          >
            {t('passwordDialog.submit')}
          </Button>
        </>
      }
    >
      <div className="ui-field">
        <label className="ui-label" htmlFor="pw-cur">
          {t('passwordDialog.current')}
        </label>
        <PasswordInput
          id="pw-cur"
          autoComplete="current-password"
          invalid={!!currentError}
          value={current}
          onChange={(e) => setCurrent(e.target.value)}
          {...labels}
        />
        {currentError ? (
          <span className="ui-help ui-help--error" role="alert">
            {currentError}
          </span>
        ) : null}
      </div>
      <div className="ui-field">
        <label className="ui-label" htmlFor="pw-new">
          {t('passwordDialog.next')}
        </label>
        <PasswordInput
          id="pw-new"
          autoComplete="new-password"
          aria-describedby="pw-new-r"
          value={next}
          onChange={(e) => setNext(e.target.value)}
          {...labels}
        />
        <Checklist
          id="pw-new-r"
          items={[
            { label: t('passwordDialog.rules.length'), ok: check.rules.length },
            { label: t('passwordDialog.rules.mixed'), ok: check.rules.mixed },
            { label: t('passwordDialog.rules.personal'), ok: check.rules.personal },
            { label: t('passwordDialog.rules.history') },
          ]}
        />
      </div>
      <div className="ui-field">
        <label className="ui-label" htmlFor="pw-cf">
          {t('passwordDialog.confirm')}
        </label>
        <PasswordInput
          id="pw-cf"
          autoComplete="new-password"
          invalid={mismatch}
          value={confirm}
          onChange={(e) => setConfirm(e.target.value)}
          {...labels}
        />
        {mismatch ? (
          <span className="ui-help ui-help--error" role="alert">
            {t('passwordDialog.mismatch')}
          </span>
        ) : null}
      </div>
      {error ? (
        <span className="ui-help ui-help--error" role="alert">
          {error}
        </span>
      ) : null}
      <Alert tone="info">{t('passwordDialog.note')}</Alert>
    </Dialog>
  )
}
