import { useDetailCrumb } from '@/app/detailCrumb'
import { useQueryClient } from '@tanstack/react-query'
import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import { useGetApiSettings } from '@/shared/api/generated/endpoints/settings/settings'
import type { SettingsResponse } from '@/shared/api/generated/models'
import { hasPermission, useAuth } from '@/shared/auth/authStore'
import { errorText } from '@/shared/i18n'
import { Button, Skeleton } from '@/shared/ui/controls'
import { EmptyState, useToast } from '@/shared/ui/feedback'
import { IconWrench } from '@/shared/ui/icons'

export const TIME_ZONES = [
  { value: 'Asia/Ho_Chi_Minh', label: '(UTC+07:00) Hà Nội, TP.HCM' },
  { value: 'Asia/Singapore', label: '(UTC+08:00) Singapore' },
  { value: 'Asia/Tokyo', label: '(UTC+09:00) Tokyo' },
  { value: 'UTC', label: '(UTC+00:00) UTC' },
]

export function useSettingsData() {
  return useGetApiSettings({ query: { retry: false } })
}

export function useSettingsCrumb(section: 'company' | 'security' | 'maintenance' | 'emailTemplates'): void {
  const { t } = useTranslation('admin')
  useDetailCrumb(t(`settings.sections.${section}`), '/admin/settings', t('settings.title'))
}

export function useCanManageSettings(): boolean {
  const { me } = useAuth()
  return hasPermission(me, 'settings.manage')
}

export function useSettingsSaver() {
  const toast = useToast()
  const queryClient = useQueryClient()
  const { t } = useTranslation('admin')

  const refresh = async () => {
    await queryClient.invalidateQueries({
      predicate: (q) => typeof q.queryKey[0] === 'string' && q.queryKey[0].startsWith('/api/settings'),
    })
    await queryClient.invalidateQueries({ queryKey: ['system-status'] })
  }

  const fail = (error: unknown) => {
    toast.show({
      tone: 'danger',
      title: error instanceof ApiError ? errorText(error.code, error.message) : errorText('NETWORK'),
    })
  }

  const done = (title?: string) => {
    toast.show({ tone: 'success', title: title ?? t('settings.saved') })
  }

  return { refresh, fail, done }
}

/** Loads the settings and renders the section once they arrive. */
export function SettingsLoader({ children }: { children: (all: SettingsResponse) => ReactNode }) {
  const { t } = useTranslation('admin')
  const query = useSettingsData()
  const all = query.data?.data.data
  if (!all) {
    if (query.isError) {
      return (
        <EmptyState
          icon={<IconWrench />}
          tone="danger"
          title={t('settings.loadFailed')}
          actions={
            <Button variant="secondary" onClick={() => void query.refetch()}>
              {t('settings.retry')}
            </Button>
          }
        />
      )
    }
    return <Skeleton />
  }
  return <>{children(all)}</>
}
