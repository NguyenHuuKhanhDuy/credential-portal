import { useNavigate } from '@tanstack/react-router'
import { useEffect, useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { postAuth2fa, postAuthLogin } from '@/shared/api/generated/endpoints/auth/auth'
import { ApiError } from '@/shared/api/errors'
import { isSessionRevoked, onSessionEvent, setAccessToken } from '@/shared/api/session'
import { AppLink } from '@/shared/lib/AppLink'
import { clearSession, reloadMe, useAuth } from '@/shared/auth/authStore'
import { errorText } from '@/shared/i18n'
import { Button, Field, Input } from '@/shared/ui/controls'
import { OtpInput } from '@/shared/ui/domain'
import { IconClock } from '@/shared/ui/icons'
import { Dialog } from '@/shared/ui/overlays'

/** Opens when refresh fails mid-session; re-authenticates in place so the open page and unsaved data survive. */
export function SessionExpiredDialog() {
  const { status } = useAuth()
  // Mounted only while signed in: signing out discards the dialog state, so an old "expired" never shows after the next sign-in.
  return status === 'authenticated' ? <SessionExpiredPrompt /> : null
}

function SessionExpiredPrompt() {
  const { t } = useTranslation('errors')
  const { me } = useAuth()
  const navigate = useNavigate()
  const [open, setOpen] = useState(false)
  const [password, setPassword] = useState('')
  const [challenge, setChallenge] = useState<string | null>(null)
  const [code, setCode] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  useEffect(() => onSessionEvent('session-expired', () => setOpen(!isSessionRevoked())), [])

  const finish = async (accessToken: string) => {
    setAccessToken(accessToken)
    await reloadMe()
    setOpen(false)
    setPassword('')
    setCode('')
    setChallenge(null)
    setError(null)
  }

  const submitPassword = async (event: FormEvent) => {
    event.preventDefault()
    if (!me?.email || !password) {
      return
    }
    setBusy(true)
    setError(null)
    try {
      const result = await postAuthLogin({ email: me.email, password })
      const data = result.data.data
      if (data?.requiresTwoFactor && data.challengeToken) {
        setChallenge(data.challengeToken)
      } else if (data?.accessToken) {
        await finish(data.accessToken)
      }
    } catch (e) {
      setError(e instanceof ApiError ? errorText(e.code, e.message) : errorText('UNKNOWN'))
    } finally {
      setBusy(false)
    }
  }

  const submitCode = async (value: string) => {
    if (!challenge) {
      return
    }
    setBusy(true)
    setError(null)
    try {
      const result = await postAuth2fa({ challengeToken: challenge, code: value })
      const token = result.data.data?.accessToken
      if (token) {
        await finish(token)
      }
    } catch (e) {
      setCode('')
      setError(e instanceof ApiError ? errorText(e.code, e.message) : errorText('UNKNOWN'))
    } finally {
      setBusy(false)
    }
  }

  const leave = () => {
    setOpen(false)
    clearSession()
    void navigate({ to: '/login' })
  }

  return (
    <Dialog
      open={open}
      onOpenChange={() => {
        /* cannot be dismissed: the user must sign in again or sign out */
      }}
      title={t('session.title')}
      description={t('session.desc')}
      icon={<IconClock />}
      iconTone="warning"
      footer={
        <>
          <Button variant="ghost" onClick={leave}>
            {t('session.signOut')}
          </Button>
          {challenge ? null : (
            <Button variant="primary" loading={busy} onClick={submitPassword}>
              {t('session.signIn')}
            </Button>
          )}
        </>
      }
    >
      {challenge ? (
        <div className="ui-field">
          <span className="ui-label">{t('session.otpTitle')}</span>
          <OtpInput
            value={code}
            onChange={setCode}
            onComplete={submitCode}
            invalid={!!error}
            disabled={busy}
            label={t('session.otpTitle')}
            autoFocus
          />
          {error ? (
            <span className="ui-help ui-help--error" role="alert">
              {error}
            </span>
          ) : null}
        </div>
      ) : (
        <form onSubmit={submitPassword} className="ui-stack">
          <Field label={t('session.email')}>
            {({ id }) => <Input id={id} size_="lg" type="email" value={me?.email ?? ''} disabled readOnly />}
          </Field>
          <div className="ui-field">
            <div className="ui-label-row">
              <label className="ui-label" htmlFor="session-password">
                {t('session.password')}
              </label>
              <AppLink to="/forgot-password" className="ui-link">
                {t('session.forgot')}
              </AppLink>
            </div>
            <Input
              id="session-password"
              aria-describedby={error ? 'session-password-error' : undefined}
              invalid={!!error}
              size_="lg"
              type="password"
              autoComplete="current-password"
              placeholder={t('session.passwordPlaceholder')}
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              autoFocus
            />
            {error ? (
              <span id="session-password-error" className="ui-help ui-help--error" role="alert">
                {error}
              </span>
            ) : null}
          </div>
        </form>
      )}
    </Dialog>
  )
}
