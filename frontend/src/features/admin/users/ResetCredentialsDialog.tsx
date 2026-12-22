import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import { postApiUsersIdResetCredentials } from '@/shared/api/generated/endpoints/users/users'
import { errorText } from '@/shared/i18n'
import { Button, Checkbox } from '@/shared/ui/controls'
import { Alert, useToast } from '@/shared/ui/feedback'
import { Dialog } from '@/shared/ui/overlays'

/** Forces another person to set a new password and/or set up 2FA again; their sessions are revoked by the server. */
export function ResetCredentialsDialog({
  target,
  onClose,
  onDone,
}: {
  target: { id: string; name: string } | null
  onClose: () => void
  onDone: () => Promise<void>
}) {
  const { t } = useTranslation('admin')
  const toast = useToast()
  const [resetPassword, setResetPassword] = useState(true)
  const [resetTwoFactor, setResetTwoFactor] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const close = () => {
    setError(null)
    setResetPassword(true)
    setResetTwoFactor(false)
    onClose()
  }

  const submit = async () => {
    if (!target) {
      return
    }
    setBusy(true)
    setError(null)
    try {
      await postApiUsersIdResetCredentials(target.id, { resetPassword, resetTwoFactor })
      toast.show({ tone: 'success', title: t('users.reset.done', { name: target.name }) })
      close()
      await onDone()
    } catch (e) {
      setError(e instanceof ApiError ? errorText(e.code, e.message) : errorText('NETWORK'))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Dialog
      open={!!target}
      onOpenChange={(next) => {
        if (!next) close()
      }}
      title={t('users.reset.title', { name: target?.name ?? '' })}
      description={t('users.reset.desc')}
      iconTone="danger"
      footer={
        <>
          <Button variant="ghost" onClick={close}>
            {t('users.reset.cancel')}
          </Button>
          <Button
            variant="danger"
            loading={busy}
            disabled={!resetPassword && !resetTwoFactor}
            onClick={() => void submit()}
          >
            {t('users.reset.confirm')}
          </Button>
        </>
      }
    >
      {error ? <Alert tone="danger">{error}</Alert> : null}
      <div className="ui-stack ui-stack--sm">
        <label className="ui-choice">
          <Checkbox checked={resetPassword} onChange={(e) => setResetPassword(e.target.checked)} />
          <span className="ui-label">{t('users.reset.password')}</span>
        </label>
        <label className="ui-choice">
          <Checkbox checked={resetTwoFactor} onChange={(e) => setResetTwoFactor(e.target.checked)} />
          <span className="ui-label">{t('users.reset.twoFactor')}</span>
        </label>
      </div>
    </Dialog>
  )
}
