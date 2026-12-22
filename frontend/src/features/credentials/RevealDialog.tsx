import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import type { RevealedValue } from '@/shared/api/generated/models'
import { AppLink } from '@/shared/lib/AppLink'
import { Button } from '@/shared/ui/controls'
import { OtpInput } from '@/shared/ui/domain'
import { Alert } from '@/shared/ui/feedback'
import { IconShield } from '@/shared/ui/icons'
import { Dialog } from '@/shared/ui/overlays'
import { linkApi } from './api'
import { errorText, type Kind } from './common'

/** Asks for the 2FA code again before a secret leaves the vault. */
export function RevealDialog({
  kind,
  linkId,
  fieldId,
  name,
  seconds,
  onClose,
  onRevealed,
}: {
  kind: Kind
  linkId: string
  fieldId: string
  name: string
  seconds: number
  onClose: () => void
  onRevealed: (value: RevealedValue) => void
}) {
  const { t } = useTranslation('credentials')
  const [code, setCode] = useState('')
  const [error, setError] = useState<string>()
  const [needsTwoFactor, setNeedsTwoFactor] = useState(false)
  const [busy, setBusy] = useState(false)

  const submit = async () => {
    if (code.replace(/\D/g, '').length < 6) {
      return
    }
    setBusy(true)
    setError(undefined)
    try {
      const result = await linkApi[kind].reveal(linkId, fieldId, { code, copy: false })
      onRevealed(result.data.data!)
    } catch (e) {
      if (e instanceof ApiError && e.code === 'CRED_REVEAL_2FA_REQUIRED') {
        setNeedsTwoFactor(true)
      } else {
        setError(errorText(e) ?? t('actions.failed'))
        setCode('')
      }
    } finally {
      setBusy(false)
    }
  }

  return (
    <Dialog
      open
      onOpenChange={(open) => !open && onClose()}
      title={t('reveal.title', { name })}
      description={t('reveal.desc')}
      icon={<IconShield />}
      iconTone="primary"
      footer={
        <>
          <Button variant="ghost" onClick={onClose}>
            {t('pick.cancel')}
          </Button>
          <Button variant="primary" loading={busy} disabled={needsTwoFactor} onClick={() => void submit()}>
            {t('reveal.confirm')}
          </Button>
        </>
      }
    >
      {needsTwoFactor ? (
        <Alert
          tone="warning"
          actions={
            <AppLink to="/admin/account/security" className="ui-btn ui-btn--secondary ui-btn--sm">
              {t('reveal.openSecurity')}
            </AppLink>
          }
        >
          {t('reveal.needTwoFactor')}
        </Alert>
      ) : (
        <form
          className="ui-field"
          onSubmit={(e) => {
            e.preventDefault()
            void submit()
          }}
        >
          <span className="ui-label">{t('reveal.code')}</span>
          <OtpInput value={code} onChange={setCode} label={t('reveal.code')} invalid={!!error} autoFocus />
          {error ? (
            <span className="ui-help ui-help--error" role="alert">
              {error}
            </span>
          ) : (
            <span className="ui-help">{t('reveal.note', { seconds })}</span>
          )}
        </form>
      )}
    </Dialog>
  )
}
