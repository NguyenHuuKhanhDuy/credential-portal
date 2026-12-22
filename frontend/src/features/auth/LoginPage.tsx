import { zodResolver } from '@hookform/resolvers/zod'
import { useNavigate, useSearch } from '@tanstack/react-router'
import { useEffect, useState } from 'react'
import { useForm } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { z } from 'zod'
import { postAuthLogin } from '@/shared/api/generated/endpoints/auth/auth'
import { ApiError } from '@/shared/api/errors'
import { startSession } from '@/shared/auth/authStore'
import { errorText } from '@/shared/i18n'
import { AppLink } from '@/shared/lib/AppLink'
import { formatMaintenanceWindow, useSystemStatus } from '@/shared/lib/maintenance'
import { Alert } from '@/shared/ui/feedback'
import { IconWrench } from '@/shared/ui/icons'
import { Button, Checkbox, Input, PasswordInput } from '@/shared/ui/controls'
import { AuthHeading, AuthSplit } from './AuthSplit'
import { safeRedirect, setPendingChallenge } from './authFlow'

type Banner = { tone: 'danger' | 'warning' | 'info'; title: string; text: string } | null

function formatCountdown(totalSeconds: number): string {
  const minutes = Math.floor(totalSeconds / 60)
  const seconds = totalSeconds % 60
  return `${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}`
}

export function LoginPage() {
  const { t, i18n } = useTranslation('auth')
  const navigate = useNavigate()
  const search = useSearch({ from: '/login' })
  const status = useSystemStatus()
  const maintenance = status.data?.maintenance
  const [banner, setBanner] = useState<Banner>(null)
  const [lockedFor, setLockedFor] = useState(0)
  const [failed, setFailed] = useState(false)

  const schema = z.object({
    email: z
      .string()
      .min(1, t('validation.required'))
      .pipe(z.email(t('validation.email'))),
    password: z.string().min(1, t('validation.required')),
    remember: z.boolean(),
  })
  type Values = z.infer<typeof schema>

  const {
    register,
    handleSubmit,
    getValues,
    formState: { errors, isSubmitting },
  } = useForm<Values>({
    resolver: zodResolver(schema),
    defaultValues: { email: '', password: '', remember: false },
  })

  const counting = lockedFor > 0
  useEffect(() => {
    if (!counting) {
      return
    }
    const timer = setInterval(() => setLockedFor((s) => Math.max(0, s - 1)), 1000)
    return () => clearInterval(timer)
  }, [counting])

  const locked = lockedFor > 0

  const onSubmit = async (values: Values) => {
    setBanner(null)
    setFailed(false)
    try {
      const result = await postAuthLogin({
        email: values.email.trim(),
        password: values.password,
        remember: values.remember,
      })
      const data = result.data.data
      if (data?.requiresTwoFactor && data.challengeToken) {
        setPendingChallenge({ challengeToken: data.challengeToken, email: values.email.trim() })
        await navigate({ to: '/login/2fa', search: { redirect: search.redirect } })
        return
      }
      if (data?.accessToken && (await startSession(data.accessToken))) {
        await navigate({ to: safeRedirect(search.redirect) })
      }
    } catch (error) {
      if (!(error instanceof ApiError)) {
        setBanner({ tone: 'danger', title: errorText('NETWORK'), text: '' })
        return
      }
      setFailed(true)
      switch (error.code) {
        case 'AUTH_INVALID_CREDENTIALS':
          setBanner({ tone: 'danger', title: t('login.invalidTitle'), text: t('login.invalidText') })
          break
        case 'AUTH_TEMP_LOCKED': {
          const seconds = (error.data as { retryAfterSeconds?: number } | undefined)?.retryAfterSeconds ?? 900
          setLockedFor(seconds)
          break
        }
        case 'AUTH_ACCOUNT_LOCKED':
          setBanner({ tone: 'warning', title: t('login.adminLockedTitle'), text: t('login.adminLockedText') })
          break
        case 'AUTH_ACCOUNT_PENDING':
          setBanner({ tone: 'info', title: t('login.pendingTitle'), text: t('login.pendingText') })
          break
        default:
          setBanner({
            tone: 'danger',
            title: errorText(error.code, error.message),
            text: error.traceId ? `${error.traceId}` : '',
          })
      }
    }
  }

  const shownBanner: Banner = locked
    ? {
        tone: 'warning',
        title: t('login.lockedTitle'),
        text: t('login.lockedText', { time: formatCountdown(lockedFor) }),
      }
    : banner

  return (
    <AuthSplit>
      <AuthHeading title={t('login.title')} desc={t('login.desc')} />
      {maintenance ? (
        <Alert
          tone="warning"
          icon={<IconWrench />}
          title={
            maintenance.message ||
            t('login.maintenanceTitle', {
              window: formatMaintenanceWindow(
                maintenance.startsAt ?? '',
                maintenance.endsAt ?? '',
                i18n.language,
              ),
            })
          }
        >
          {t('login.maintenanceText')}
        </Alert>
      ) : null}
      <form className="ui-auth__form" onSubmit={handleSubmit(onSubmit)} noValidate>
        {shownBanner ? (
          <Alert tone={shownBanner.tone} title={shownBanner.title} role="alert">
            {shownBanner.text}
          </Alert>
        ) : null}
        <div className="ui-field">
          <label className="ui-label" htmlFor="login-email">
            {t('login.email')}
          </label>
          <Input
            id="login-email"
            size_="lg"
            type="email"
            autoComplete="username"
            placeholder={t('login.emailPlaceholder')}
            invalid={!!errors.email || (failed && !locked)}
            disabled={locked}
            aria-describedby={errors.email ? 'login-email-err' : undefined}
            {...register('email')}
          />
          {errors.email ? (
            <span id="login-email-err" className="ui-help ui-help--error" role="alert">
              {errors.email.message}
            </span>
          ) : null}
        </div>
        <div className="ui-field">
          <div className="ui-label-row">
            <label className="ui-label" htmlFor="login-password">
              {t('login.password')}
            </label>
            <AppLink to="/forgot-password" className="ui-link">
              {t('login.forgot')}
            </AppLink>
          </div>
          <PasswordInput
            id="login-password"
            size_="lg"
            autoComplete="current-password"
            placeholder={t('login.passwordPlaceholder')}
            showLabel={t('login.showPassword')}
            hideLabel={t('login.hidePassword')}
            invalid={!!errors.password || (failed && !locked)}
            disabled={locked}
            {...register('password')}
          />
          {errors.password ? (
            <span className="ui-help ui-help--error" role="alert">
              {errors.password.message}
            </span>
          ) : null}
        </div>
        <label className="ui-choice">
          <Checkbox disabled={locked} {...register('remember')} />
          <span>{t('login.remember')}</span>
        </label>
        <Button type="submit" variant="primary" size="lg" block loading={isSubmitting} disabled={locked}>
          {t('login.submit')}
        </Button>
        {locked ? (
          <AppLink
            to="/forgot-password"
            search={{ email: getValues('email') }}
            className="ui-btn ui-btn--secondary ui-btn--lg ui-btn--block"
          >
            {t('login.reset')}
          </AppLink>
        ) : null}
      </form>
      <div className="ui-auth__foot">{t('login.foot')}</div>
    </AuthSplit>
  )
}
