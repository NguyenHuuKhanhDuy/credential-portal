import { useTranslation } from 'react-i18next'
import { useSettingsCrumb } from '@/features/admin/settings/settingsCommon'
import { useGetApiEmailTemplates } from '@/shared/api/generated/endpoints/email-templates/email-templates'
import { formatRelative } from '@/shared/i18n'
import { AppLink } from '@/shared/lib/AppLink'
import { Button, Skeleton } from '@/shared/ui/controls'
import { Table, TableWrap, Th } from '@/shared/ui/data'
import { EmptyState } from '@/shared/ui/feedback'
import { IconLock, IconMail } from '@/shared/ui/icons'
import { ContentBadge } from './ContentBadge'

export function EmailTemplatesPage() {
  const { t } = useTranslation('admin')
  useSettingsCrumb('emailTemplates')
  const query = useGetApiEmailTemplates({ query: { retry: false } })
  const items = query.data?.data.data ?? []

  if (query.isError) {
    return (
      <EmptyState
        icon={<IconMail />}
        title={t('emailTemplates.loadFailed')}
        actions={<Button onClick={() => void query.refetch()}>{t('emailTemplates.retry')}</Button>}
      />
    )
  }
  if (query.isPending) {
    return <Skeleton />
  }

  return (
    <>
      <TableWrap>
        <Table>
          <thead>
            <tr>
              <Th width={36}>{t('emailTemplates.cols.template')}</Th>
              <Th width={18}>{t('emailTemplates.cols.to')}</Th>
              <Th width={12}>{t('emailTemplates.cols.optional')}</Th>
              <Th width={16}>{t('emailTemplates.cols.content')}</Th>
              <Th width={18}>{t('emailTemplates.cols.lastEdit')}</Th>
            </tr>
          </thead>
          <tbody>
            {items.map((item) => {
              const key = item.key ?? ''
              const edited = (item.customizedLanguages ?? []).length > 0
              return (
                <tr key={key}>
                  <th scope="row">
                    <AppLink
                      to="/admin/settings/email-templates/$key"
                      params={{ key }}
                      className="ui-cell-link"
                    >
                      {t(`emailTemplates.items.${key}.name`, { defaultValue: key })}
                    </AppLink>
                    <div className="ui-meta">
                      {t('emailTemplates.sendWhen', {
                        when: t(`emailTemplates.items.${key}.when`, { defaultValue: '' }),
                      })}
                    </div>
                  </th>
                  <td>{t(`emailTemplates.items.${key}.to`, { defaultValue: '' })}</td>
                  <td>
                    {item.mandatory ? (
                      <span className="ui-badge ui-badge--outline" title={t('emailTemplates.mandatoryHint')}>
                        <IconLock />
                        {t('emailTemplates.mandatory')}
                      </span>
                    ) : (
                      <span className="ui-muted">{t('emailTemplates.optional')}</span>
                    )}
                  </td>
                  <td>
                    <ContentBadge languages={item.customizedLanguages ?? []} />
                  </td>
                  <td className="ui-muted">
                    {edited && item.updatedAt
                      ? `${item.updatedBy ?? ''} · ${formatRelative(item.updatedAt)}`
                      : '—'}
                  </td>
                </tr>
              )
            })}
          </tbody>
        </Table>
      </TableWrap>
      <p className="ui-meta">{t('emailTemplates.footnote')}</p>
    </>
  )
}
