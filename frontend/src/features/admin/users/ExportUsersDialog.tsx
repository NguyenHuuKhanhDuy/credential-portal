import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import { downloadFile } from '@/shared/api/http'
import { errorText } from '@/shared/i18n'
import { Button, Checkbox } from '@/shared/ui/controls'
import { Alert, useToast } from '@/shared/ui/feedback'
import { IconCheck, IconDownload } from '@/shared/ui/icons'
import { Dialog } from '@/shared/ui/overlays'
import type { moreBody } from './UsersFilter'

export type ExportFilter = {
  search?: string
  status?: string
  departmentId?: string
  more: ReturnType<typeof moreBody>
}

/** Chooses who and which columns to export. Small files download at once; large ones are prepared in the background. */
export function ExportUsersDialog({
  open,
  people,
  total,
  statusLabel,
  filter,
  onClose,
}: {
  open: boolean
  /** The people ticked in the list. */
  people: { id: string; name: string }[]
  total: number
  statusLabel: string
  filter: ExportFilter
  onClose: () => void
}) {
  const { t } = useTranslation('admin')
  const toast = useToast()
  const [scope, setScope] = useState<'selected' | 'filter'>(people.length > 0 ? 'selected' : 'filter')
  const [roles, setRoles] = useState(true)
  const [security, setSecurity] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const effective = people.length === 0 ? 'filter' : scope

  const run = async () => {
    setBusy(true)
    setError(null)
    try {
      const queued = await downloadFile('/api/users/export', 'users.csv', {
        method: 'POST',
        body: {
          search: filter.search ?? null,
          status: filter.status ?? null,
          more: filter.more,
          departmentId: filter.departmentId ?? null,
          ids: effective === 'selected' ? people.map((p) => p.id) : null,
          includeRoles: roles,
          includeSecurity: security,
        },
      })
      if (queued) {
        const seconds = queued.estimateSeconds
        const when =
          seconds < 90
            ? t('users.exportDialog.seconds', { count: seconds })
            : t('users.exportDialog.minutes', { count: Math.round(seconds / 60) })
        toast.show({
          tone: 'info',
          title: t('users.exportDialog.queuedTitle', { kind: t('users.exportDialog.kind.users') }),
          text: t('users.exportDialog.queuedText', { rows: queued.rows.toLocaleString(), when }),
        })
      }
      onClose()
    } catch (e) {
      setError(e instanceof ApiError ? errorText(e.code, e.message) : errorText('NETWORK'))
    } finally {
      setBusy(false)
    }
  }

  const names =
    people
      .slice(0, 3)
      .map((p) => p.name)
      .join(', ') + (people.length > 3 ? '…' : '')
  const options: Array<{ key: 'selected' | 'filter'; title: string; sub: string }> = []
  if (people.length > 0) {
    options.push({
      key: 'selected',
      title: t('users.exportDialog.selected', { count: people.length }),
      sub: names,
    })
  }
  options.push({
    key: 'filter',
    title: t('users.exportDialog.filter'),
    sub: t('users.exportDialog.filterSub', { status: statusLabel, total }),
  })

  return (
    <Dialog
      open={open}
      onOpenChange={(next) => {
        if (!next) {
          onClose()
        }
      }}
      size="md"
      icon={<IconDownload />}
      iconTone="primary"
      title={t('users.exportDialog.title')}
      description={t('users.exportDialog.desc')}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            {t('users.exportDialog.cancel')}
          </Button>
          <Button variant="primary" loading={busy} onClick={() => void run()}>
            <IconDownload />
            {t('users.exportDialog.submit')}
          </Button>
        </>
      }
    >
      {error ? <Alert tone="danger">{error}</Alert> : null}
      <div className="ui-field">
        <span className="ui-label" id="ex-l">
          {t('users.exportDialog.who')}
        </span>
        <div className="ui-stack ui-stack--sm" role="radiogroup" aria-labelledby="ex-l">
          {options.map((option) => (
            <button
              key={option.key}
              type="button"
              className="ui-option ui-option--compact"
              role="radio"
              aria-checked={effective === option.key}
              onClick={() => setScope(option.key)}
            >
              <span className="ui-option__text">
                <span className="ui-option__title">{option.title}</span>
                <span className="ui-option__sub">{option.sub}</span>
              </span>
              <span className="ui-option__mark">{effective === option.key ? <IconCheck /> : null}</span>
            </button>
          ))}
        </div>
      </div>
      <div className="ui-field" role="group" aria-labelledby="ex-c">
        <span className="ui-label" id="ex-c">
          {t('users.exportDialog.columns')}
        </span>
        <label className="ui-choice">
          <Checkbox checked disabled readOnly />
          <span className="ui-choice__text">
            <span className="ui-choice__title">{t('users.exportDialog.basic')}</span>
            <span className="ui-choice__desc">{t('users.exportDialog.basicDesc')}</span>
          </span>
        </label>
        <label className="ui-choice">
          <Checkbox checked={roles} onChange={(e) => setRoles(e.target.checked)} />
          <span className="ui-choice__text">
            <span className="ui-choice__title">{t('users.exportDialog.roles')}</span>
          </span>
        </label>
        <label className="ui-choice">
          <Checkbox checked={security} onChange={(e) => setSecurity(e.target.checked)} />
          <span className="ui-choice__text">
            <span className="ui-choice__title">{t('users.exportDialog.security')}</span>
            <span className="ui-choice__desc">{t('users.exportDialog.securityDesc')}</span>
          </span>
        </label>
      </div>
      <p className="ui-meta">{t('users.exportDialog.note')}</p>
    </Dialog>
  )
}
