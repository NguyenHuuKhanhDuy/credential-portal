import { toDataURL } from 'qrcode'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import { refreshOnce } from '@/shared/api/http'
import {
  postMe2faConfirm,
  postMe2faDisable,
  postMe2faRecoveryCodes,
  postMe2faSetup,
} from '@/shared/api/generated/endpoints/me/me'
import { reloadMe, useAuth } from '@/shared/auth/authStore'
import { errorText } from '@/shared/i18n'
import { Button, Checkbox, Choice, Input } from '@/shared/ui/controls'
import { OtpInput } from '@/shared/ui/domain'
import { Alert } from '@/shared/ui/feedback'
import { IconCopy, IconDownload, IconShield } from '@/shared/ui/icons'
import { Dialog } from '@/shared/ui/overlays'

function groupKey(value: string) {
  return value
    .replace(/\s+/g, '')
    .replace(/(.{4})/g, '$1 ')
    .trim()
    .toUpperCase()
}

/** The recovery codes are shown once: "Done" only works after the user ticks that they saved them. */
function RecoveryCodesDialog({
  open,
  codes,
  step3,
  onDone,
}: {
  open: boolean
  codes: string[]
  step3: boolean
  onDone: () => void
}) {
  const { t } = useTranslation('staff')
  const [saved, setSaved] = useState(false)

  const download = () => {
    const blob = new Blob([codes.join('\n') + '\n'], { type: 'text/plain' })
    const url = URL.createObjectURL(blob)
    const link = document.createElement('a')
    link.href = url
    link.download = 'recovery-codes.txt'
    link.click()
    URL.revokeObjectURL(url)
  }

  return (
    <Dialog
      open={open}
      onOpenChange={() => {
        /* only "Done" closes it */
      }}
      size="md"
      title={t('twoFactorDialog.codesTitle')}
      description={step3 ? t('twoFactorDialog.step', { n: 3 }) : undefined}
      icon={<IconShield />}
      iconTone="primary"
      footer={
        <Button variant="primary" disabled={!saved} onClick={onDone}>
          {t('twoFactorDialog.finish')}
        </Button>
      }
    >
      {step3 ? (
        <Alert tone="success" title={t('twoFactorDialog.enabledTitle')}>
          {t('twoFactorDialog.enabledText')}
        </Alert>
      ) : null}
      <p className="ui-page-desc">{t('twoFactorDialog.codesHelp')}</p>
      <ul className="ui-codes" aria-label={t('twoFactorDialog.codesLabel')}>
        {codes.map((c) => (
          <li key={c}>{c}</li>
        ))}
      </ul>
      <div className="ui-toolbar">
        <Button variant="secondary" size="sm" onClick={download}>
          <IconDownload />
          {t('twoFactorDialog.download')}
        </Button>
        <Button
          variant="secondary"
          size="sm"
          onClick={() => void navigator.clipboard?.writeText(codes.join('\n'))}
        >
          <IconCopy />
          {t('twoFactorDialog.copy')}
        </Button>
      </div>
      <Choice
        control={<Checkbox checked={saved} onChange={(e) => setSaved(e.target.checked)} />}
        title={t('twoFactorDialog.ack')}
      />
    </Dialog>
  )
}

export function EnableTwoFactorDialog({ open, onClose }: { open: boolean; onClose: () => void }) {
  const { t } = useTranslation('staff')
  const { me } = useAuth()
  const [step, setStep] = useState<1 | 2>(1)
  const [secret, setSecret] = useState('')
  const [qr, setQr] = useState('')
  const [code, setCode] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [codes, setCodes] = useState<string[] | null>(null)

  useEffect(() => {
    if (!open) {
      return
    }
    let cancelled = false
    void (async () => {
      try {
        const result = await postMe2faSetup()
        const data = result.data.data
        if (cancelled || !data?.otpAuthUri) {
          return
        }
        setSecret(data.secretKey ?? '')
        setQr(await toDataURL(data.otpAuthUri, { margin: 0, width: 128 }))
      } catch (e) {
        if (!cancelled) {
          setError(e instanceof ApiError ? errorText(e.code, e.message) : errorText('NETWORK'))
        }
      }
    })()
    return () => {
      cancelled = true
    }
  }, [open])

  const close = () => {
    setStep(1)
    setSecret('')
    setQr('')
    setCode('')
    setError(null)
    setCodes(null)
    onClose()
  }

  const confirm = async (value: string) => {
    setBusy(true)
    setError(null)
    try {
      const result = await postMe2faConfirm({ code: value })
      setCodes(result.data.data?.recoveryCodes ?? [])
      await refreshOnce()
      await reloadMe()
    } catch (e) {
      setCode('')
      setError(
        e instanceof ApiError && e.code === 'AUTH_2FA_INVALID'
          ? t('twoFactorDialog.invalid')
          : e instanceof ApiError
            ? errorText(e.code, e.message)
            : errorText('NETWORK'),
      )
    } finally {
      setBusy(false)
    }
  }

  if (codes) {
    return <RecoveryCodesDialog open={open} codes={codes} step3 onDone={close} />
  }

  return (
    <Dialog
      open={open}
      onOpenChange={(next) => {
        if (!next) {
          close()
        }
      }}
      size="md"
      title={t('twoFactorDialog.title')}
      description={
        step === 1
          ? `${t('twoFactorDialog.step', { n: 1 })} · ${t('twoFactorDialog.scanTitle')}`
          : `${t('twoFactorDialog.step', { n: 2 })} · ${t('twoFactorDialog.codeTitle')}`
      }
      icon={<IconShield />}
      iconTone="primary"
      footer={
        step === 1 ? (
          <>
            <Button variant="secondary" onClick={close}>
              {t('twoFactorDialog.cancel')}
            </Button>
            <Button variant="primary" disabled={!secret} onClick={() => setStep(2)}>
              {t('twoFactorDialog.continue')}
            </Button>
          </>
        ) : (
          <>
            <Button
              variant="secondary"
              onClick={() => {
                setCode('')
                setError(null)
                setStep(1)
              }}
            >
              {t('twoFactorDialog.back')}
            </Button>
            <Button
              variant="primary"
              loading={busy}
              disabled={code.length < 6}
              onClick={() => void confirm(code)}
            >
              {t('twoFactorDialog.next')}
            </Button>
          </>
        )
      }
    >
      {step === 1 ? (
        <div className="ui-qr-row">
          <div className="ui-qr">{qr ? <img src={qr} alt={t('twoFactorDialog.qrAlt')} /> : null}</div>
          <div className="ui-stack ui-stack--sm">
            <p className="ui-page-desc">{t('twoFactorDialog.scanHelp')}</p>
            <div className="ui-field">
              <label className="ui-label" htmlFor="tfa-key">
                {t('twoFactorDialog.secret')}
              </label>
              <span className="ui-input-wrap">
                <Input id="tfa-key" className="ui-mono has-action" readOnly value={groupKey(secret)} />
                <Button
                  variant="ghost"
                  size="sm"
                  icon
                  className="ui-input-wrap__action"
                  aria-label={t('twoFactorDialog.copyKey')}
                  onClick={() => void navigator.clipboard?.writeText(secret)}
                >
                  <IconCopy />
                </Button>
              </span>
              <span className="ui-help">{t('twoFactorDialog.account', { name: me?.email ?? '' })}</span>
            </div>
            {error ? (
              <span className="ui-help ui-help--error" role="alert">
                {error}
              </span>
            ) : null}
          </div>
        </div>
      ) : (
        <div className="ui-field">
          <span className="ui-label">{t('twoFactorDialog.code')}</span>
          <OtpInput
            value={code}
            onChange={setCode}
            onComplete={(v) => void confirm(v)}
            invalid={!!error}
            disabled={busy || !secret}
            label={t('twoFactorDialog.code')}
          />
          {error ? (
            <span className="ui-help ui-help--error" role="alert">
              {error}
            </span>
          ) : null}
        </div>
      )}
    </Dialog>
  )
}

export function DisableTwoFactorDialog({ open, onClose }: { open: boolean; onClose: () => void }) {
  const { t } = useTranslation('staff')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const close = () => {
    setPassword('')
    setError(null)
    onClose()
  }

  const submit = async () => {
    setBusy(true)
    setError(null)
    try {
      await postMe2faDisable({ password })
      await reloadMe()
      close()
    } catch (e) {
      setError(e instanceof ApiError ? errorText(e.code, e.message) : errorText('NETWORK'))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Dialog
      open={open}
      onOpenChange={(next) => {
        if (!next) close()
      }}
      title={t('disableDialog.title')}
      description={t('disableDialog.desc')}
      iconTone="danger"
      footer={
        <>
          <Button variant="ghost" onClick={close}>
            {t('disableDialog.cancel')}
          </Button>
          <Button variant="danger" loading={busy} disabled={!password} onClick={() => void submit()}>
            {t('disableDialog.confirm')}
          </Button>
        </>
      }
    >
      <div className="ui-field">
        <label className="ui-label" htmlFor="disable-2fa-pw">
          {t('disableDialog.password')}
        </label>
        <Input
          id="disable-2fa-pw"
          type="password"
          autoComplete="current-password"
          invalid={!!error}
          value={password}
          onChange={(e) => setPassword(e.target.value)}
        />
        {error ? (
          <span className="ui-help ui-help--error" role="alert">
            {error}
          </span>
        ) : null}
      </div>
    </Dialog>
  )
}

/** Issues a new set of recovery codes (the old set stops working) after the password is confirmed. */
export function RegenerateCodesDialog({ open, onClose }: { open: boolean; onClose: () => void }) {
  const { t } = useTranslation('staff')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [codes, setCodes] = useState<string[] | null>(null)

  const close = () => {
    setPassword('')
    setError(null)
    setCodes(null)
    onClose()
  }

  const submit = async () => {
    setBusy(true)
    setError(null)
    try {
      const result = await postMe2faRecoveryCodes({ password })
      setCodes(result.data.data?.recoveryCodes ?? [])
    } catch (e) {
      setError(e instanceof ApiError ? errorText(e.code, e.message) : errorText('NETWORK'))
    } finally {
      setBusy(false)
    }
  }

  if (codes) {
    return <RecoveryCodesDialog open={open} codes={codes} step3={false} onDone={close} />
  }

  return (
    <Dialog
      open={open}
      onOpenChange={(next) => {
        if (!next) close()
      }}
      title={t('regenDialog.title')}
      description={t('regenDialog.desc')}
      footer={
        <>
          <Button variant="ghost" onClick={close}>
            {t('regenDialog.cancel')}
          </Button>
          <Button variant="primary" loading={busy} disabled={!password} onClick={() => void submit()}>
            {t('regenDialog.confirm')}
          </Button>
        </>
      }
    >
      <div className="ui-field">
        <label className="ui-label" htmlFor="regen-pw">
          {t('regenDialog.password')}
        </label>
        <Input
          id="regen-pw"
          type="password"
          autoComplete="current-password"
          invalid={!!error}
          value={password}
          onChange={(e) => setPassword(e.target.value)}
        />
        {error ? (
          <span className="ui-help ui-help--error" role="alert">
            {error}
          </span>
        ) : null}
      </div>
    </Dialog>
  )
}
