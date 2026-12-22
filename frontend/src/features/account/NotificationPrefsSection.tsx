import { useContext } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import {
  getGetMeNotificationPreferencesQueryKey,
  putMeNotificationPreferences,
  useGetMeNotificationPreferences,
} from '@/shared/api/generated/endpoints/me/me'
import type { NotificationPreferenceDto } from '@/shared/api/generated/models'
import { errorText } from '@/shared/i18n'
import { Checkbox, Skeleton } from '@/shared/ui/controls'
import { SectionHead, SectionHeadContext } from './SectionHead'
import { Table, TableWrap, Th } from '@/shared/ui/data'
import { EmptyState, useToast } from '@/shared/ui/feedback'

/** Every change saves at once; mandatory types are shown ticked and locked. */
export function NotificationPrefsSection() {
  const { t } = useTranslation('admin')
  const toast = useToast()
  const queryClient = useQueryClient()
  const query = useGetMeNotificationPreferences({ query: { retry: false } })
  const items = query.data?.data.data ?? []

  const change = async (item: NotificationPreferenceDto, patch: Partial<NotificationPreferenceDto>) => {
    const next = items.map((row) => (row.type === item.type ? { ...row, ...patch } : row))
    queryClient.setQueryData(getGetMeNotificationPreferencesQueryKey(), (old: typeof query.data) =>
      old ? { ...old, data: { ...old.data, data: next } } : old,
    )
    try {
      await putMeNotificationPreferences({
        items: next
          .filter((row) => !row.mandatory)
          .map((row) => ({ type: row.type ?? '', inApp: row.inApp ?? false, email: row.email ?? false })),
      })
      toast.show({ tone: 'success', title: t('account.prefs.saved') })
    } catch (error) {
      toast.show({
        tone: 'danger',
        title: error instanceof ApiError ? errorText(error.code, error.message) : errorText('NETWORK'),
      })
      await queryClient.invalidateQueries({ queryKey: getGetMeNotificationPreferencesQueryKey() })
    }
  }

  const withHeading = useContext(SectionHeadContext)
  if (query.isPending) {
    return <Skeleton />
  }
  if (query.isError) {
    return <EmptyState tone="danger" title={t('account.prefs.loadFailed')} />
  }

  return (
    <section>
      {withHeading ? (
        <SectionHead section="notifications" />
      ) : (
        <h2 className="ui-section-title">{t('account.prefs.title')}</h2>
      )}
      <TableWrap>
        <Table>
          <thead>
            <tr>
              <Th width={64}>{t('account.prefs.when')}</Th>
              <Th width={18}>{t('account.prefs.inApp')}</Th>
              <Th width={18}>{t('account.prefs.email')}</Th>
            </tr>
          </thead>
          <tbody>
            {items.map((item) => {
              const name = t(`notifications.typeNames.${item.type ?? ''}`, { defaultValue: item.type })
              return (
                <tr key={item.type}>
                  <th scope="row">
                    {name}
                    {item.mandatory ? (
                      <>
                        {' '}
                        <span className="ui-badge ui-badge--outline ui-badge--sm">
                          {t('account.prefs.required')}
                        </span>
                      </>
                    ) : null}
                  </th>
                  <td>
                    <Checkbox
                      aria-label={t('account.prefs.inAppFor', { name })}
                      checked={item.inApp ?? false}
                      disabled={item.mandatory}
                      onChange={(e) => void change(item, { inApp: e.target.checked })}
                    />
                  </td>
                  <td>
                    <Checkbox
                      aria-label={t('account.prefs.emailFor', { name })}
                      checked={item.email ?? false}
                      disabled={item.mandatory}
                      onChange={(e) => void change(item, { email: e.target.checked })}
                    />
                  </td>
                </tr>
              )
            })}
          </tbody>
        </Table>
      </TableWrap>
      <p className="ui-meta">{t('account.prefs.note')}</p>
    </section>
  )
}
