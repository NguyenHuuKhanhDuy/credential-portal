import { useParams } from '@tanstack/react-router'
import { useQuery } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import { downloadFile } from '@/shared/api/http'
import { errorText } from '@/shared/i18n'
import { AppLink } from '@/shared/lib/AppLink'
import { Button } from '@/shared/ui/controls'
import { EmptyState } from '@/shared/ui/feedback'
import { IconCheckCircle, IconWarning } from '@/shared/ui/icons'
import { Page } from '@/shared/ui/layout'

/** Landing page of the link in the "export is ready" notification: starts the download and says when the link is no longer valid. */
export function ExportDownloadPage() {
  const { t } = useTranslation('admin')
  const { id } = useParams({ strict: false }) as { id: string }
  const file = useQuery({
    queryKey: ['export-download', id],
    retry: false,
    staleTime: Infinity,
    gcTime: 0,
    queryFn: async () => {
      await downloadFile(`/api/exports/${id}`, 'export.csv')
      return true
    },
  })

  if (file.isPending) {
    return (
      <Page>
        <EmptyState title={t('users.exportDialog.page.downloading')} />
      </Page>
    )
  }
  if (file.isError) {
    const error = file.error
    return (
      <Page>
        <EmptyState
          tone="warning"
          icon={<IconWarning />}
          title={t('users.exportDialog.page.title')}
          text={error instanceof ApiError ? errorText(error.code, error.message) : errorText('NETWORK')}
          actions={
            <AppLink to="/admin" className="ui-btn ui-btn--secondary">
              {t('users.exportDialog.page.back')}
            </AppLink>
          }
        />
      </Page>
    )
  }
  return (
    <Page>
      <EmptyState
        tone="success"
        icon={<IconCheckCircle />}
        title={t('users.exportDialog.page.done')}
        text={t('users.exportDialog.page.doneText')}
        actions={
          <>
            <Button variant="secondary" onClick={() => void file.refetch()}>
              {t('users.exportDialog.page.again')}
            </Button>
            <AppLink to="/admin" className="ui-btn ui-btn--primary">
              {t('users.exportDialog.page.back')}
            </AppLink>
          </>
        }
      />
    </Page>
  )
}
