import { useParams } from '@tanstack/react-router'
import { useTranslation } from 'react-i18next'
import { useDetailCrumb } from '@/app/detailCrumb'
import { useGetApiAuditLogsId } from '@/shared/api/generated/endpoints/audit/audit'
import { useAuth } from '@/shared/auth/authStore'
import { formatDateTime } from '@/shared/i18n'
import { AppLink } from '@/shared/lib/AppLink'
import { Mono } from '@/shared/ui/admin'
import { Avatar, Badge, Button, initialsOf, Skeleton, toneFor } from '@/shared/ui/controls'
import { DescriptionList } from '@/shared/ui/admin'
import { Th } from '@/shared/ui/data'
import { EmptyState, useToast } from '@/shared/ui/feedback'
import { IconChevronLeft, IconCopy, IconShield } from '@/shared/ui/icons'
import { Card, Page } from '@/shared/ui/layout'

const TARGET_ROUTES: Record<string, string> = {
  AppUser: '/admin/users',
  User: '/admin/users',
  AppRole: '/admin/roles',
  Role: '/admin/roles',
  Department: '/admin/departments',
  EmailTemplate: '/admin/settings/email-templates',
}

function eventCode(id: string) {
  return `evt_${id.replace(/-/g, '').slice(0, 10)}`
}

function shortSession(id: string) {
  const compact = id.replace(/-/g, '')
  return `ses_${compact.slice(0, 4)}…${compact.slice(-4)}`
}

export function AuditDetailPage() {
  const { id } = useParams({ strict: false }) as { id: string }
  return <AuditDetailView key={id} id={id} />
}

function AuditDetailView({ id }: { id: string }) {
  const { t } = useTranslation('admin')
  const { me } = useAuth()
  const toast = useToast()
  const query = useGetApiAuditLogsId(id, { query: { retry: false } })
  const log = query.data?.data.data
  useDetailCrumb(
    log ? `${t('auditDetail.event')} ${eventCode(id)}` : undefined,
    '/admin/audit',
    t('audit.title'),
  )

  const copy = async () => {
    try {
      await navigator.clipboard.writeText(eventCode(id))
      toast.show({ tone: 'success', title: t('auditDetail.copied') })
    } catch {
      toast.show({ tone: 'danger', title: t('auditDetail.copyFailed') })
    }
  }

  if (!log) {
    return (
      <Page>
        {query.isError ? (
          <EmptyState
            icon={<IconShield />}
            title={t('auditDetail.loadFailed')}
            actions={
              <AppLink to="/admin/audit" className="ui-btn ui-btn--secondary">
                {t('auditDetail.back')}
              </AppLink>
            }
          />
        ) : (
          <Skeleton />
        )}
      </Page>
    )
  }

  const entity = log.entityType ?? ''
  const base = TARGET_ROUTES[entity]
  const changes = log.changes ?? []
  const entityLabel = log.entityName || t(`auditDetail.entities.${entity}`, { defaultValue: entity })

  return (
    <Page>
      <div className="ui-page-head ui-page-head--top">
        <AppLink
          to="/admin/audit"
          className="ui-btn ui-btn--secondary ui-btn--icon"
          aria-label={t('auditDetail.back')}
        >
          <IconChevronLeft />
        </AppLink>
        <span className="ui-role__mark ui-tint-1">
          <IconShield />
        </span>
        <div>
          <div className="ui-title-row">
            <h1 className="ui-page-title">
              {log.summary
                ? t(`audit.summaries.${log.summary}`, { defaultValue: log.summary })
                : t(`audit.actions.${log.action ?? 'Update'}`)}
            </h1>
            <Badge>{entityLabel}</Badge>
          </div>
          <p className="ui-page-desc">
            {t('auditDetail.desc', {
              actor: log.actorName ?? '',
              action: t(`audit.actions.${log.action ?? 'Update'}`).toLowerCase(),
              count: changes.length,
            })}
          </p>
          <p className="ui-meta">
            {formatDateTime(log.at ?? '', me?.preferences?.timeZone)} · {t('auditDetail.event')}{' '}
            <Mono>{eventCode(id)}</Mono>
          </p>
        </div>
        <div className="ui-toolbar ui-spacer">
          <Button variant="secondary" onClick={() => void copy()}>
            <IconCopy />
            {t('auditDetail.copy')}
          </Button>
        </div>
      </div>

      <div className="ui-grid ui-grid--2">
        <Card title={t('auditDetail.where.title')}>
          <DescriptionList
            items={[
              {
                label: t('auditDetail.where.actor'),
                value: (
                  <>
                    <Avatar
                      size="sm"
                      initials={initialsOf(log.actorName ?? '')}
                      tone={toneFor(log.actorId ?? log.actorName ?? '')}
                    />{' '}
                    {log.actorId ? (
                      <AppLink to={`/admin/users/${log.actorId}`} className="ui-link">
                        {log.actorName}
                      </AppLink>
                    ) : (
                      log.actorName
                    )}
                    {log.actorRole ? (
                      <>
                        {' '}
                        <Badge tone="primary" small>
                          {log.actorRole}
                        </Badge>
                      </>
                    ) : null}
                  </>
                ),
              },
              { label: t('auditDetail.where.ip'), value: log.ipAddress ? <Mono>{log.ipAddress}</Mono> : '—' },
              { label: t('auditDetail.where.device'), value: log.deviceLabel || '—' },
              {
                label: t('auditDetail.where.session'),
                value: log.sessionId ? <Mono>{shortSession(log.sessionId)}</Mono> : '—',
              },
            ]}
          />
        </Card>
        <Card title={t('auditDetail.target.title')}>
          <DescriptionList
            items={[
              { label: t('auditDetail.target.type'), value: entityLabel },
              {
                label: t('auditDetail.target.name'),
                value: log.targetName ? (
                  base && log.entityId ? (
                    <AppLink to={`${base}/${log.entityId}`} className="ui-link">
                      {log.targetName}
                    </AppLink>
                  ) : (
                    log.targetName
                  )
                ) : (
                  '—'
                ),
              },
              { label: t('auditDetail.target.action'), value: t(`audit.actions.${log.action ?? 'Update'}`) },
              { label: t('auditDetail.target.id'), value: log.entityId ? <Mono>{log.entityId}</Mono> : '—' },
            ]}
          />
        </Card>
      </div>

      <Card title={t('auditDetail.changes.title')} desc={t('auditDetail.changes.desc')}>
        {changes.length === 0 ? (
          <p className="ui-meta">{t('auditDetail.changes.none')}</p>
        ) : (
          <table className="ui-diff">
            <thead>
              <tr>
                <Th width={30}>{t('auditDetail.changes.field')}</Th>
                <Th width={35}>{t('auditDetail.changes.before')}</Th>
                <Th width={35}>{t('auditDetail.changes.after')}</Th>
              </tr>
            </thead>
            <tbody>
              {changes.map((change, index) => (
                <tr key={index}>
                  <th scope="row">
                    {change.fieldName ||
                      t(`auditDetail.fields.${change.field ?? ''}`, { defaultValue: change.field })}
                  </th>
                  {change.secret ? (
                    <td className="ui-diff__new" colSpan={2}>
                      {t('auditDetail.changes.secret')}
                    </td>
                  ) : (
                    <>
                      <td className="ui-diff__old">
                        {change.old ?? (
                          <span className="ui-diff__none">{t('auditDetail.changes.empty')}</span>
                        )}
                      </td>
                      <td className="ui-diff__new">
                        {change.new ?? (
                          <span className="ui-diff__none">{t('auditDetail.changes.empty')}</span>
                        )}
                      </td>
                    </>
                  )}
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </Card>
      <p className="ui-meta">{t('auditDetail.readOnly')}</p>
    </Page>
  )
}
