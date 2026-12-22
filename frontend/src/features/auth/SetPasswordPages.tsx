import { zodResolver } from '@hookform/resolvers/zod'
import { useNavigate, useSearch } from '@tanstack/react-router'
import { useState, type ReactNode } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { z } from 'zod'
import {
  postAuthAcceptInvite,
  postAuthInvitation,
  postAuthLogin,
  postAuthResetPassword,
} from '@/shared/api/generated/endpoints/auth/auth'
import { ApiError } from '@/shared/api/errors'
import { errorText } from '@/shared/i18n'
import { AppLink } from '@/shared/lib/AppLink'
import { useQuery } from '@tanstack/react-query'
import { startSession } from '@/shared/auth/authStore'
import { checkPassword, MIN_PASSWORD_LENGTH } from '@/shared/lib/passwordRules'
import { Checklist, StrengthMeter } from '@/shared/ui/admin'
import { IconClock } from '@/shared/ui/icons'
import { Button, Input, PasswordInput } from '@/shared/ui/controls'
import { Alert, useToast } from '@/shared/ui/feedback'
import { useBrand } from '@/shared/lib/useBrand'
import { AuthHeading, AuthSplit, escapeHtml, Rich } from './AuthSplit'
import { setPendingChallenge } from './authFlow'

function usePasswordForm() {
  const { t } = useTranslation('auth')
  const strong = z
    .string()
    .min(MIN_PASSWORD_LENGTH, t('validation.passwordMin'))
    .regex(/[A-Z]/, t('validation.passwordMin'))
    .regex(/[a-z]/, t('validation.passwordMin'))
    .regex(/[0-9]/, t('validation.passwordMin'))
  const schema = z
    .object({ password: strong, confirm: z.string() })
    .refine((v) => v.password === v.confirm, { path: ['confirm'], message: t('validation.mismatch') })
  type Values = z.infer<typeof schema>
  return useForm<Values>({ resolver: zodResolver(schema), defaultValues: { password: '', confirm: '' } })
}

function PasswordFields({
  form,
  describedBy,
  meter,
  rules,
  confirmPlaceholder,
}: {
  form: ReturnType<typeof usePasswordForm>
  describedBy?: string
  meter?: ReactNode
  rules?: ReactNode
  confirmPlaceholder?: string
}) {
  const { t } = useTranslation('auth')
  const {
    register,
    formState: { errors },
  } = form
  const labels = { showLabel: t('login.showPassword'), hideLabel: t('login.hidePassword') }
  return (
    <>
      <div className="ui-field">
        <label className="ui-label" htmlFor="new-password">
          {t('reset.password')}
        </label>
        <PasswordInput
          id="new-password"
          size_="lg"
          autoComplete="new-password"
          invalid={!!errors.password}
          aria-describedby={describedBy}
          {...labels}
          {...register('password')}
        />
        {meter}
        {rules}
        {errors.password ? (
          <span className="ui-help ui-help--error" role="alert">
            {errors.password.message}
          </span>
        ) : null}
      </div>
      <div className="ui-field">
        <label className="ui-label" htmlFor="confirm-password">
          {t('reset.confirm')}
        </label>
        <PasswordInput
          id="confirm-password"
          size_="lg"
          autoComplete="new-password"
          placeholder={confirmPlaceholder}
          invalid={!!errors.confirm}
          {...labels}
          {...register('confirm')}
        />
        {errors.confirm ? (
          <span className="ui-help ui-help--error" role="alert">
            {errors.confirm.message}
          </span>
        ) : null}
      </div>
    </>
  )
}

export function ResetPasswordPage() {
  const { t } = useTranslation('auth')
  const navigate = useNavigate()
  const toast = useToast()
  const { uid, token } = useSearch({ from: '/reset-password' })
  const form = usePasswordForm()
  const [error, setError] = useState<string | null>(null)

  if (!uid || !token) {
    return (
      <AuthSplit back>
        <AuthHeading title={t('reset.title')} />
        <Alert tone="danger">{t('reset.invalidLink')}</Alert>
        <AppLink to="/forgot-password" className="ui-btn ui-btn--secondary ui-btn--lg ui-btn--block">
          {t('reset.requestNew')}
        </AppLink>
      </AuthSplit>
    )
  }

  const onSubmit = async (values: { password: string }) => {
    setError(null)
    try {
      await postAuthResetPassword({ userId: uid, token, newPassword: values.password })
      toast.show({ tone: 'success', title: t('reset.done') })
      await navigate({ to: '/login', search: {} })
    } catch (e) {
      setError(
        e instanceof ApiError && e.code === 'AUTH_RESET_TOKEN_INVALID'
          ? t('reset.invalidLink')
          : e instanceof ApiError
            ? errorText(e.code, e.message)
            : errorText('NETWORK'),
      )
    }
  }

  return (
    <AuthSplit back>
      <AuthHeading title={t('reset.title')} desc={t('reset.desc')} />
      <form className="ui-auth__form" onSubmit={form.handleSubmit(onSubmit)} noValidate>
        {error ? <Alert tone="danger">{error}</Alert> : null}
        <PasswordFields form={form} />
        <Button type="submit" variant="primary" size="lg" block loading={form.formState.isSubmitting}>
          {t('reset.submit')}
        </Button>
      </form>
    </AuthSplit>
  )
}

export function AcceptInvitePage() {
  const { t, i18n } = useTranslation('auth')
  const brand = useBrand()
  const navigate = useNavigate()
  const { token } = useSearch({ from: '/accept-invite' })
  const form = usePasswordForm()
  const [error, setError] = useState<string | null>(null)
  const invitation = useQuery({
    queryKey: ['invitation', token],
    enabled: !!token,
    retry: false,
    queryFn: async () => (await postAuthInvitation({ token: token ?? '' })).data.data,
  })
  const info = invitation.data
  const password = useWatch({ control: form.control, name: 'password' })
  const check = checkPassword(password, info?.email ?? '', info?.fullName ?? '')

  if (!token || invitation.isError) {
    return (
      <AuthSplit back>
        <AuthHeading title={t('invite.invalidTitle')} />
        <Alert tone="danger">{t('invite.invalid')}</Alert>
      </AuthSplit>
    )
  }
  if (invitation.isPending || !info) {
    return null
  }
  if (info.status === 'expired') {
    const date = new Intl.DateTimeFormat(i18n.language, {
      day: '2-digit',
      month: '2-digit',
      year: 'numeric',
    }).format(new Date(info.expiresAt ?? ''))
    return (
      <AuthSplit>
        <div className="ui-auth__hero">
          <span className="ui-empty__icon ui-empty__icon--warning">
            <IconClock />
          </span>
          <AuthHeading
            title={t('invite.expiredTitle')}
            desc={
              <Rich
                html={t('invite.expiredDesc', {
                  email: escapeHtml(info.email ?? ''),
                  date,
                  days: info.validDays ?? 7,
                })}
              />
            }
          />
        </div>
        <div className="ui-auth__form">
          <AppLink to="/login" search={{}} className="ui-btn ui-btn--secondary ui-btn--lg ui-btn--block">
            {t('invite.toLogin')}
          </AppLink>
        </div>
      </AuthSplit>
    )
  }

  const onSubmit = async (values: { password: string }) => {
    setError(null)
    try {
      await postAuthAcceptInvite({ token, password: values.password })
    } catch (e) {
      setError(e instanceof ApiError ? errorText(e.code, e.message) : errorText('NETWORK'))
      return
    }
    try {
      const result = await postAuthLogin({
        email: info.email ?? '',
        password: values.password,
        remember: false,
      })
      const data = result.data.data
      if (data?.requiresTwoFactor && data.challengeToken) {
        setPendingChallenge({ challengeToken: data.challengeToken, email: info.email ?? '' })
        await navigate({ to: '/login/2fa', search: {} })
        return
      }
      if (data?.accessToken && (await startSession(data.accessToken))) {
        await navigate({ to: '/' })
        return
      }
    } catch {
      // The account is active already; fall through to the sign-in page.
    }
    await navigate({ to: '/login', search: {} })
  }

  const rules = [
    { label: t('invite.rules.length'), ok: check.rules.length },
    { label: t('invite.rules.mixed'), ok: check.rules.mixed },
    { label: t('invite.rules.personal'), ok: check.rules.personal },
    { label: t('invite.rules.history'), ok: false },
  ]

  return (
    <AuthSplit>
      <AuthHeading
        title={t('invite.title', { name: info.fullName })}
        desc={t('invite.desc', { company: brand.name })}
      />
      <form className="ui-auth__form" onSubmit={form.handleSubmit(onSubmit)} noValidate>
        {error ? <Alert tone="danger">{error}</Alert> : null}
        <div className="ui-field">
          <label className="ui-label" htmlFor="invite-email">
            {t('invite.email')}
          </label>
          <Input
            id="invite-email"
            size_="lg"
            type="email"
            autoComplete="username"
            value={info.email ?? ''}
            disabled
            readOnly
          />
        </div>
        <PasswordFields
          form={form}
          describedBy="invite-rules"
          meter={<StrengthMeter level={check.level} />}
          rules={<Checklist id="invite-rules" items={rules} />}
          confirmPlaceholder={t('invite.confirmPlaceholder')}
        />
        <Button type="submit" variant="primary" size="lg" block loading={form.formState.isSubmitting}>
          {t('invite.submit')}
        </Button>
      </form>
    </AuthSplit>
  )
}
