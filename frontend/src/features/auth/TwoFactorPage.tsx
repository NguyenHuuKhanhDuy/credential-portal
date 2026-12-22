import { useNavigate, useSearch } from '@tanstack/react-router'
import { useEffect, useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { postAuth2fa } from '@/shared/api/generated/endpoints/auth/auth'
import { ApiError } from '@/shared/api/errors'
import { startSession } from '@/shared/auth/authStore'
import { errorText } from '@/shared/i18n'
import { Button, Input } from '@/shared/ui/controls'
import { OtpInput } from '@/shared/ui/domain'
import { AuthHeading, AuthSplit, escapeHtml, Rich } from './AuthSplit'
import { getPendingChallenge, safeRedirect, setPendingChallenge } from './authFlow'

export function TwoFactorPage() {
  const { t } = useTranslation('auth')
  const navigate = useNavigate()
  const search = useSearch({ from: '/login/2fa' })
  const pending = getPendingChallenge()
  const [code, setCode] = useState('')
  const [recovery, setRecovery] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    if (!pending) {
      void navigate({ to: '/login', search: { redirect: search.redirect } })
    }
  }, [pending, navigate, search.redirect])

  if (!pending) {
    return null
  }

  const submit = async (value: string) => {
    if (busy || !value) {
      return
    }
    setBusy(true)
    setError(null)
    try {
      const result = await postAuth2fa({
        challengeToken: pending.challengeToken,
        code: value,
        useRecoveryCode: recovery,
      })
      const token = result.data.data?.accessToken
      if (token && (await startSession(token))) {
        setPendingChallenge(null)
        await navigate({ to: safeRedirect(search.redirect) })
      }
    } catch (e) {
      setCode('')
      if (e instanceof ApiError && e.code === 'AUTH_2FA_CHALLENGE_INVALID') {
        setPendingChallenge(null)
        setError(t('twoFactor.expired'))
        void navigate({ to: '/login', search: { redirect: search.redirect } })
      } else if (e instanceof ApiError && e.code === 'AUTH_2FA_INVALID') {
        setError(t('twoFactor.invalid'))
      } else {
        setError(e instanceof ApiError ? errorText(e.code, e.message) : errorText('NETWORK'))
      }
    } finally {
      setBusy(false)
    }
  }

  const onSubmit = (event: FormEvent) => {
    event.preventDefault()
    void submit(code)
  }

  return (
    <AuthSplit back>
      <AuthHeading
        title={t('twoFactor.title')}
        desc={<Rich html={t('twoFactor.desc', { email: escapeHtml(pending.email) })} />}
      />
      <form className="ui-auth__form" onSubmit={onSubmit} noValidate>
        {recovery ? (
          <div className="ui-field">
            <label className="ui-label" htmlFor="recovery-code">
              {t('twoFactor.recoveryCode')}
            </label>
            <Input
              id="recovery-code"
              size_="lg"
              autoComplete="one-time-code"
              placeholder={t('twoFactor.recoveryPlaceholder')}
              value={code}
              invalid={!!error}
              onChange={(e) => setCode(e.target.value)}
              autoFocus
            />
            {error ? (
              <span className="ui-help ui-help--error" role="alert">
                {error}
              </span>
            ) : null}
          </div>
        ) : (
          <div className="ui-field">
            <span className="ui-label" id="otp-label">
              {t('twoFactor.code')}
            </span>
            <OtpInput
              value={code}
              onChange={setCode}
              onComplete={(v) => void submit(v)}
              invalid={!!error}
              disabled={busy}
              label={t('twoFactor.code')}
              autoFocus
            />
            {error ? (
              <span className="ui-help ui-help--error" role="alert">
                {error}
              </span>
            ) : (
              <span className="ui-help">{t('twoFactor.help')}</span>
            )}
          </div>
        )}
        <Button type="submit" variant="primary" size="lg" block loading={busy}>
          {t('twoFactor.submit')}
        </Button>
      </form>
      <div className="ui-auth__foot">
        {recovery ? null : <>{t('twoFactor.foot')} </>}
        <button
          type="button"
          className="ui-link"
          onClick={() => {
            setRecovery(!recovery)
            setCode('')
            setError(null)
          }}
        >
          {recovery ? t('twoFactor.useApp') : t('twoFactor.useRecovery')}
        </button>
      </div>
    </AuthSplit>
  )
}
