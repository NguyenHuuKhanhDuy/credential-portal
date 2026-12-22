import { useQuery } from '@tanstack/react-query'
import { useSearch } from '@tanstack/react-router'
import { useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import { postAuthConfirmEmailChange } from '@/shared/api/generated/endpoints/auth/auth'
import { errorText } from '@/shared/i18n'
import { AppLink } from '@/shared/lib/AppLink'
import { Alert } from '@/shared/ui/feedback'
import { IconCheckCircle } from '@/shared/ui/icons'
import { AuthHeading, AuthSplit } from './AuthSplit'

/** Landing page of the link sent to the new address of an email change. The link is confirmed once, on arrival. */
export function ConfirmEmailPage() {
  const { t } = useTranslation('auth')
  const { token } = useSearch({ from: '/confirm-email' })
  const confirmation = useQuery({
    queryKey: ['confirm-email', token],
    enabled: !!token,
    retry: false,
    staleTime: Infinity,
    gcTime: 0,
    queryFn: async () => {
      await postAuthConfirmEmailChange({ token: token ?? '' })
      return true
    },
  })

  if (!token) {
    return (
      <AuthSplit back>
        <AuthHeading title={t('confirmEmail.invalidTitle')} />
        <Alert tone="danger">{t('confirmEmail.invalid')}</Alert>
      </AuthSplit>
    )
  }
  if (confirmation.isPending) {
    return null
  }
  if (confirmation.isError) {
    const error = confirmation.error
    return (
      <AuthSplit back>
        <AuthHeading title={t('confirmEmail.invalidTitle')} />
        <Alert tone="danger">
          {error instanceof ApiError ? errorText(error.code, error.message) : errorText('NETWORK')}
        </Alert>
      </AuthSplit>
    )
  }
  return (
    <AuthSplit>
      <div className="ui-auth__hero">
        <span className="ui-empty__icon ui-empty__icon--success">
          <IconCheckCircle />
        </span>
        <AuthHeading title={t('confirmEmail.doneTitle')} desc={t('confirmEmail.doneDesc')} />
      </div>
      <AppLink to="/login" search={{}} className="ui-btn ui-btn--primary ui-btn--lg ui-btn--block">
        {t('confirmEmail.signIn')}
      </AppLink>
    </AuthSplit>
  )
}
