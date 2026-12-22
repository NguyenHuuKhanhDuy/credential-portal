import { zodResolver } from '@hookform/resolvers/zod'
import { useNavigate, useSearch } from '@tanstack/react-router'
import { useEffect, useState } from 'react'
import { useForm } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { z } from 'zod'
import { postAuthForgotPassword } from '@/shared/api/generated/endpoints/auth/auth'
import { ApiError } from '@/shared/api/errors'
import { errorText } from '@/shared/i18n'
import { Alert } from '@/shared/ui/feedback'
import { Button, Input } from '@/shared/ui/controls'
import { IconMail } from '@/shared/ui/icons'
import { AuthHeading, AuthSplit, escapeHtml, Rich } from './AuthSplit'

const RESEND_SECONDS = 60

export function ForgotPasswordPage() {
  const { t } = useTranslation('auth')
  const navigate = useNavigate()
  const search = useSearch({ from: '/forgot-password' })
  const [sentTo, setSentTo] = useState<string | null>(null)
  const [wait, setWait] = useState(0)
  const [serverError, setServerError] = useState<string | null>(null)

  const schema = z.object({
    email: z
      .string()
      .min(1, t('validation.required'))
      .pipe(z.email(t('validation.email'))),
  })
  type Values = z.infer<typeof schema>
  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<Values>({
    resolver: zodResolver(schema),
    defaultValues: { email: search.email ?? '' },
  })

  const counting = wait > 0
  useEffect(() => {
    if (!counting) {
      return
    }
    const timer = setInterval(() => setWait((s) => Math.max(0, s - 1)), 1000)
    return () => clearInterval(timer)
  }, [counting])

  const send = async (email: string) => {
    setServerError(null)
    try {
      await postAuthForgotPassword({ email: email.trim() })
      setSentTo(email.trim())
      setWait(RESEND_SECONDS)
    } catch (error) {
      setServerError(error instanceof ApiError ? errorText(error.code, error.message) : errorText('NETWORK'))
    }
  }

  if (sentTo) {
    return (
      <AuthSplit>
        <div className="ui-auth__hero">
          <span className="ui-empty__icon ui-empty__icon--success">
            <IconMail />
          </span>
          <AuthHeading
            title={t('forgot.sentTitle')}
            desc={<Rich html={t('forgot.sentDesc', { email: escapeHtml(sentTo) })} />}
          />
        </div>
        <div className="ui-auth__form">
          {serverError ? <Alert tone="danger">{serverError}</Alert> : null}
          <Button
            variant="secondary"
            size="lg"
            block
            onClick={() => void navigate({ to: '/login', search: {} })}
          >
            {t('backToLogin')}
          </Button>
        </div>
        <div className="ui-auth__foot">
          {wait > 0 ? (
            <Rich html={t('forgot.sentFoot', { seconds: wait })} />
          ) : (
            <>
              {t('forgot.sentFootReady')}{' '}
              <button type="button" className="ui-link" onClick={() => void send(sentTo)}>
                {t('forgot.resend')}
              </button>
            </>
          )}
        </div>
      </AuthSplit>
    )
  }

  return (
    <AuthSplit back>
      <AuthHeading title={t('forgot.title')} desc={t('forgot.desc')} />
      <form className="ui-auth__form" onSubmit={handleSubmit((v) => send(v.email))} noValidate>
        {serverError ? <Alert tone="danger">{serverError}</Alert> : null}
        <div className="ui-field">
          <label className="ui-label" htmlFor="forgot-email">
            {t('login.email')}
          </label>
          <Input
            id="forgot-email"
            size_="lg"
            type="email"
            autoComplete="username"
            placeholder={t('login.emailPlaceholder')}
            invalid={!!errors.email}
            {...register('email')}
          />
          {errors.email ? (
            <span className="ui-help ui-help--error" role="alert">
              {errors.email.message}
            </span>
          ) : null}
        </div>
        <Button type="submit" variant="primary" size="lg" block loading={isSubmitting}>
          {t('forgot.submit')}
        </Button>
      </form>
    </AuthSplit>
  )
}
