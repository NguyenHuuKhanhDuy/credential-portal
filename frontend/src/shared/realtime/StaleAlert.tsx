import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Button } from '../ui/controls'
import { Alert } from '../ui/feedback'

function clock(at: string | null): string {
  return at
    ? new Intl.DateTimeFormat('vi-VN', { hour: '2-digit', minute: '2-digit', hour12: false }).format(
        new Date(at),
      )
    : ''
}

export type Stale = { by: string | null; at: string | null }

/** Warns that someone else saved the record while it was being edited; saving waits for "load new version". */
export function StaleAlert({
  stale,
  what,
  title,
  text,
  onLoad,
  actions,
}: {
  stale: Stale
  what: 'role' | 'department' | 'settings' | 'emailTemplate' | 'user' | 'profile'
  title?: string
  text?: ReactNode
  onLoad: () => void
  actions?: ReactNode
}) {
  const { t } = useTranslation('realtime')
  return (
    <Alert
      tone="warning"
      title={
        title ??
        t('stale.title', {
          by: stale.by ?? t('stale.someone'),
          what: t(`stale.what.${what}`),
          time: clock(stale.at),
        })
      }
      actions={
        <>
          {actions}
          <Button variant="secondary" size="sm" onClick={onLoad}>
            {t('stale.load')}
          </Button>
        </>
      }
    >
      {text ?? t('stale.text')}
    </Alert>
  )
}

/** Under a field both people changed: what the other person saved. */
export function ConflictHint({ conflict }: { conflict: { theirs: unknown } | null }) {
  const { t } = useTranslation('realtime')
  if (!conflict) {
    return null
  }
  const value = conflict.theirs
  const readable =
    typeof value === 'string' || typeof value === 'number'
      ? String(value) || t('stale.empty')
      : value === null || value === undefined
        ? t('stale.empty')
        : null
  return (
    <span className="ui-help ui-help--error" role="alert">
      {readable === null || readable.startsWith('data:')
        ? t('stale.conflictOther')
        : t('stale.conflict', { value: readable })}
    </span>
  )
}
