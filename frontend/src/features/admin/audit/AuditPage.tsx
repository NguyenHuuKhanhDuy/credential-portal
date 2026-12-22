import { useNavigate, useSearch } from '@tanstack/react-router'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useGetApiAuditLogs, useGetApiAuditLogsActors } from '@/shared/api/generated/endpoints/audit/audit'
import { AuditAction } from '@/shared/api/generated/models'
import { downloadFile } from '@/shared/api/http'
import { hasPermission, useAuth } from '@/shared/auth/authStore'
import { currentLanguage, formatDayTime } from '@/shared/i18n'
import { AppLink } from '@/shared/lib/AppLink'
import { Avatar, Button, Input, Select, Skeleton, Tag, initialsOf, toneFor } from '@/shared/ui/controls'
import { FilterBar, Table, TableWrap, Th } from '@/shared/ui/data'
import { EmptyState, Pager, PagerBar, useToast } from '@/shared/ui/feedback'
import { IconDownload, IconGear, IconSearch } from '@/shared/ui/icons'
import { DateRangePicker } from '@/shared/ui/dateRange'
import { presetOf, presetRange, addDays, startOfDayIso, todayIn } from '@/shared/ui/dateRange/dates'
import { Page, PageHead, Toolbar } from '@/shared/ui/layout'

const PAGE_SIZE = 20

type Patch = Partial<{
  q: string
  actor: string
  action: AuditAction
  from: string
  to: string
  page: number
}>

export function AuditPage() {
  const { t } = useTranslation('admin')
  const { me } = useAuth()
  const toast = useToast()
  const navigate = useNavigate()
  const search = useSearch({ from: '/admin/audit' })
  const page = search.page ?? 1
  const [text, setText] = useState(search.q ?? '')
  const [openedAt] = useState(() => Date.now())
  const canExport = hasPermission(me, 'audit.export')
  const timeZone = me?.preferences?.timeZone ?? Intl.DateTimeFormat().resolvedOptions().timeZone
  const today = todayIn(timeZone, new Date(openedAt))
  // Without a usable pair of days in the address the page shows the last seven.
  const range =
    search.from && search.to && search.from <= search.to
      ? { from: search.from, to: search.to }
      : presetRange('last7', today)
  const rangeKey = presetOf(range, today) ?? 'custom'
  // From the first day's midnight up to, not including, the midnight after the last day.
  const span = {
    from: startOfDayIso(range.from, timeZone),
    to: startOfDayIso(addDays(range.to, 1), timeZone),
  }

  const update = (patch: Patch) => {
    void navigate({
      to: '/admin/audit',
      search: (prev: Record<string, unknown>) => ({ ...prev, page: 1, ...patch }) as never,
      replace: true,
    })
  }

  useEffect(() => {
    const handle = setTimeout(() => {
      if ((search.q ?? '') !== text.trim()) {
        update({ q: text.trim() || undefined })
      }
    }, 300)
    return () => clearTimeout(handle)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [text])

  const actors = useGetApiAuditLogsActors()
  const actorList = actors.data?.data.data ?? []

  const filters = {
    Search: search.q,
    ActorId: search.actor,
    Action: search.action,
    From: span.from,
    To: span.to,
  }
  const list = useGetApiAuditLogs(
    { ...filters, Page: page, Limit: PAGE_SIZE },
    { query: { placeholderData: (prev) => prev } },
  )
  const rows = list.data?.data.data ?? []
  const total = list.data?.data.paging?.totalItem ?? 0
  const totalPages = Math.max(1, list.data?.data.paging?.totalPage ?? 1)
  const from = total === 0 ? 0 : (page - 1) * PAGE_SIZE + 1
  const to = from + rows.length - 1
  const number = (value: number) => value.toLocaleString(currentLanguage() === 'vi' ? 'vi-VN' : 'en-GB')

  const actorName = actorList.find((a) => a.id === search.actor)?.name ?? ''
  const hasFilter = Boolean(search.q || search.actor || search.action)
  const filteredEmpty = !list.isPending && !list.isError && total === 0 && hasFilter
  const overall = useGetApiAuditLogs(
    { From: span.from, To: span.to, Page: 1, Limit: 1 },
    { query: { enabled: filteredEmpty } },
  )
  const overallTotal = overall.data?.data.paging?.totalItem ?? 0
  const noData = !list.isPending && !list.isError && total === 0 && !hasFilter
  const clearFilters = () => {
    setText('')
    update({ q: undefined, actor: undefined, action: undefined })
  }

  const exportCsv = async () => {
    const query = new URLSearchParams()
    for (const [key, value] of Object.entries(filters)) {
      if (value) {
        query.set(key, value)
      }
    }
    try {
      const queued = await downloadFile(`/api/audit-logs/export?${query.toString()}`, 'audit.csv')
      if (queued) {
        const when =
          queued.estimateSeconds < 90
            ? t('users.exportDialog.seconds', { count: queued.estimateSeconds })
            : t('users.exportDialog.minutes', { count: Math.round(queued.estimateSeconds / 60) })
        toast.show({
          tone: 'info',
          title: t('users.exportDialog.queuedTitle', { kind: t('users.exportDialog.kind.audit') }),
          text: t('users.exportDialog.queuedText', { rows: number(queued.rows), when }),
        })
      }
    } catch {
      toast.show({
        tone: 'danger',
        title: t('audit.exportFailed'),
        actionLabel: t('users.exportDialog.retry'),
        onAction: () => void exportCsv(),
      })
    }
  }

  return (
    <Page>
      <PageHead
        title={t('audit.title')}
        desc={t('audit.desc')}
        actions={
          canExport ? (
            <Button variant="secondary" onClick={() => void exportCsv()}>
              <IconDownload />
              {t('audit.exportCsv')}
            </Button>
          ) : null
        }
      />
      <Toolbar>
        <div className="ui-input-wrap ui-search">
          <IconSearch />
          <Input
            aria-label={t('audit.searchLabel')}
            placeholder={t('audit.searchPlaceholder')}
            value={text}
            disabled={noData}
            onChange={(e) => setText(e.target.value)}
          />
        </div>
        <Select
          aria-label={t('audit.actorFilter')}
          value={search.actor ?? ''}
          disabled={noData}
          onChange={(e) => update({ actor: e.target.value || undefined })}
        >
          <option value="">{t('audit.actorAll')}</option>
          {actorList.map((actor) => (
            <option key={actor.id} value={actor.id}>
              {actor.name}
            </option>
          ))}
        </Select>
        <Select
          aria-label={t('audit.actionFilter')}
          value={search.action ?? ''}
          disabled={noData}
          onChange={(e) => update({ action: (e.target.value || undefined) as AuditAction | undefined })}
        >
          <option value="">{t('audit.all')}</option>
          {Object.values(AuditAction).map((a) => (
            <option key={a} value={a}>
              {t(`audit.actions.${a}`)}
            </option>
          ))}
        </Select>
        <div className="ui-pop ui-spacer">
          <DateRangePicker
            value={range}
            today={today}
            disabled={noData}
            onApply={(next) => update({ from: next.from, to: next.to })}
          />
        </div>
      </Toolbar>
      {search.actor || search.action ? (
        <FilterBar label={t('audit.filtering')}>
          {search.actor ? (
            <Tag onRemove={() => update({ actor: undefined })} removeLabel={t('audit.removeActor')}>
              {t('audit.tagActor', { name: actorName })}
            </Tag>
          ) : null}
          {search.action ? (
            <Tag onRemove={() => update({ action: undefined })} removeLabel={t('audit.removeAction')}>
              {t('audit.tagAction', { name: t(`audit.actions.${search.action}`) })}
            </Tag>
          ) : null}
          <Button variant="ghost" size="sm" onClick={clearFilters}>
            {t('audit.clearFilters')}
          </Button>
        </FilterBar>
      ) : null}
      <TableWrap>
        <Table wide>
          <thead>
            <tr>
              <Th width={15}>{t('audit.cols.time')}</Th>
              <Th width={22}>{t('audit.cols.actor')}</Th>
              <Th width={30}>{t('audit.cols.action')}</Th>
              <Th width={20}>{t('audit.cols.entity')}</Th>
              <Th width={13}>{t('audit.cols.ip')}</Th>
            </tr>
          </thead>
          {list.isPending ? (
            <tbody>
              {Array.from({ length: 8 }, (_, i) => (
                <tr key={i}>
                  <td colSpan={5}>
                    <Skeleton width="100%" />
                  </td>
                </tr>
              ))}
            </tbody>
          ) : list.isError ? null : (
            <tbody>
              {rows.map((row) => {
                const detail = `/admin/audit/${row.id}`
                const title = row.summary
                  ? t(`audit.summaries.${row.summary}`, { defaultValue: row.summary })
                  : t(`audit.actions.${row.action ?? 'Update'}`)
                const isSystem = !row.actorId
                const name = isSystem ? t('audit.system') : (row.actorName ?? '')
                return (
                  <tr key={row.id}>
                    <td className="ui-muted">{formatDayTime(row.at, timeZone)}</td>
                    <td>
                      <div className="ui-cell-user">
                        {isSystem ? (
                          <Avatar size="sm" initials="" icon={<IconGear />} />
                        ) : (
                          <Avatar size="sm" initials={initialsOf(name)} tone={toneFor(row.actorId ?? name)} />
                        )}
                        <span className={isSystem ? 'ui-muted' : undefined}>{name}</span>
                      </div>
                    </td>
                    <th scope="row">
                      <div className="ui-cell-user__name">
                        <AppLink to={detail} className="ui-cell-link">
                          {title}
                        </AppLink>
                      </div>
                      <div className="ui-cell-user__sub">{row.entityName || row.entityType}</div>
                    </th>
                    <td>
                      {row.targetName ? (
                        <AppLink to={detail} className="ui-cell-link">
                          {row.targetName}
                        </AppLink>
                      ) : (
                        <span className="ui-muted">—</span>
                      )}
                    </td>
                    <td className="ui-mono">{row.ipAddress || '—'}</td>
                  </tr>
                )
              })}
            </tbody>
          )}
        </Table>
        {list.isError ? (
          <EmptyState
            tone="danger"
            title={t('audit.error.title')}
            actions={
              <Button variant="secondary" onClick={() => void list.refetch()}>
                {t('audit.error.retry')}
              </Button>
            }
          />
        ) : null}
        {!list.isPending && !list.isError && rows.length === 0 ? (
          hasFilter ? (
            <EmptyState
              title={t('audit.emptyFiltered.title')}
              text={
                actorName && search.action
                  ? t('audit.emptyActorAction', {
                      actor: actorName,
                      verb: t(`audit.verbs.${search.action}`),
                      range: t(`audit.showingRange.${rangeKey}`),
                    })
                  : t('audit.emptyFiltered.text')
              }
              actions={
                rangeKey === 'last7' ? (
                  <Button variant="secondary" onClick={() => update(presetRange('last30', today))}>
                    {t('audit.seeLast30')}
                  </Button>
                ) : null
              }
            />
          ) : (
            <EmptyState title={t('audit.empty.title')} text={t('audit.empty.text')} />
          )
        ) : null}
      </TableWrap>
      {filteredEmpty ? (
        <PagerBar
          summary={
            <span
              dangerouslySetInnerHTML={{ __html: t('audit.noResults', { total: number(overallTotal) }) }}
            />
          }
        />
      ) : null}
      {total > 0 ? (
        <PagerBar
          summary={
            <span
              dangerouslySetInnerHTML={{
                __html: t('audit.showing', {
                  from,
                  to,
                  total: number(total),
                  range: t(`audit.showingRange.${rangeKey}`),
                }),
              }}
            />
          }
        >
          <Pager
            page={page}
            totalPages={totalPages}
            onPage={(p) => update({ page: p })}
            labels={{ nav: t('audit.pager.nav'), prev: t('audit.pager.prev'), next: t('audit.pager.next') }}
          />
        </PagerBar>
      ) : null}
    </Page>
  )
}
