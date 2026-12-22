import { useNavigate, useSearch } from '@tanstack/react-router'
import { useEffect, useState } from 'react'
import { Trans, useTranslation } from 'react-i18next'
import {
  useGetApiCredentialsRequests,
  useGetApiCredentialsRequestsCounts,
} from '@/shared/api/generated/endpoints/credential-requests/credential-requests'
import {
  useGetApiCredentialsShares,
  useGetApiCredentialsSharesCounts,
} from '@/shared/api/generated/endpoints/credential-shares/credential-shares'
import { hasPermission, useAuth } from '@/shared/auth/authStore'
import { AppLink } from '@/shared/lib/AppLink'
import { Avatar, Button, Input, initialsOf, Segmented, Skeleton, Tag, toneFor } from '@/shared/ui/controls'
import { FilterBar, Table, TableWrap, Th } from '@/shared/ui/data'
import { EmptyState, Pager, PagerBar } from '@/shared/ui/feedback'
import {
  IconCopy,
  IconFilter,
  IconKey,
  IconMore,
  IconPlus,
  IconSearch,
  IconSearchOff,
  IconSend,
} from '@/shared/ui/icons'
import { Page, PageHead, Toolbar } from '@/shared/ui/layout'
import { Menu, MenuItem } from '@/shared/ui/overlays'
import { closedText, dayAndTime, StatusBadge, type Kind } from './common'
import { Meter } from './Meter'
import { LinkDialogs, type LinkAction } from './LinkDialogs'
import { LinkMenuItems } from './linkMenu'
import { useCredentialOptions } from './options'
import { TemplatePicker } from './TemplatePicker'

const PAGE_SIZE = 10
const WIDTHS = { requests: [33, 18, 16, 11, 16, 6], shares: [31, 17, 14, 17, 15, 6] }
const TABS = {
  requests: ['all', 'waiting', 'received', 'closed'],
  shares: ['all', 'active', 'closed'],
} as const

export type LinkSearch = { tab?: string; q?: string; creator?: string; page?: number }

export function RequestListPage() {
  return <LinkListPage kind="requests" key="requests" />
}

export function ShareListPage() {
  return <LinkListPage kind="shares" key="shares" />
}

function LinkListPage({ kind }: { kind: Kind }) {
  const { t } = useTranslation('credentials')
  const me = useAuth().me
  const navigate = useNavigate()
  const search = useSearch({ strict: false }) as LinkSearch
  const { timeZone } = useCredentialOptions()
  const requests = kind === 'requests'
  const canCreate = hasPermission(me, requests ? 'credential_requests.manage' : 'credential_shares.manage')
  const tab = search.tab ?? 'all'
  const page = search.page ?? 1
  const [text, setText] = useState(search.q ?? '')
  const [action, setAction] = useState<LinkAction | null>(null)
  const [picking, setPicking] = useState(false)

  const update = (patch: LinkSearch) => {
    void navigate({
      to: `/admin/credentials/${kind}`,
      search: { ...search, page: undefined, ...patch } as never,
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

  const params = {
    filter: tab === 'all' ? undefined : tab,
    search: search.q,
    creatorId: search.creator,
    page,
    limit: PAGE_SIZE,
  }
  const requestList = useGetApiCredentialsRequests(params, {
    query: { enabled: requests, placeholderData: (prev) => prev },
  })
  const shareList = useGetApiCredentialsShares(params, {
    query: { enabled: !requests, placeholderData: (prev) => prev },
  })
  const list = requests ? requestList : shareList
  const requestCounts = useGetApiCredentialsRequestsCounts({ query: { enabled: requests } })
  const shareCounts = useGetApiCredentialsSharesCounts({ query: { enabled: !requests } })
  const counts = (requests ? requestCounts : shareCounts).data?.data.data

  const rows = list.data?.data.data ?? []
  const total = list.data?.data.paging?.totalItem ?? 0
  const totalPages = Math.max(1, list.data?.data.paging?.totalPage ?? 1)
  const creators = counts?.creators ?? []
  const creator = creators.find((c) => c.id === search.creator)
  const nothingYet = counts?.all === 0

  const countOf = (key: string) => {
    if (key === 'all') {
      return counts?.all
    }
    if (key === 'closed') {
      return counts?.closed
    }
    return key === 'received' ? counts?.received : counts?.open
  }

  const create = () => void navigate({ to: `/admin/credentials/${kind}/new` })
  const createButton = canCreate ? (
    <Button variant="primary" onClick={create}>
      <IconPlus />
      {t(`list.${kind}.create`)}
    </Button>
  ) : null

  const clear = () => {
    setText('')
    update({ q: undefined, creator: undefined, tab: undefined })
  }

  const columns = requests
    ? ['link', 'creator', 'status', 'auth', 'expires', 'actions']
    : ['link', 'creator', 'status', 'views', 'expires', 'actions']

  const table = (
    <Table>
      <thead>
        <tr>
          {columns.map((column, i) => (
            <Th key={column} width={WIDTHS[kind][i]}>
              {column === 'actions' ? (
                <span className="ui-sr-only">{t('list.cols.actions')}</span>
              ) : (
                t(`list.cols.${column}`)
              )}
            </Th>
          ))}
        </tr>
      </thead>
      <tbody>
        {list.isPending
          ? Array.from({ length: 4 }, (_, i) => (
              <tr key={i}>
                {columns.map((column) => (
                  <td key={column}>
                    <Skeleton />
                  </td>
                ))}
              </tr>
            ))
          : rows.map((row) => {
              const id = row.id ?? ''
              const title = row.title ?? ''
              const name = row.createdByName ?? ''
              return (
                <tr key={id}>
                  <th scope="row">
                    <div className="ui-cell-user__name">
                      <AppLink to={`/admin/credentials/${kind}/${id}`} className="ui-cell-link">
                        {title}
                      </AppLink>
                    </div>
                    <div className="ui-cell-user__sub">{row.recipientEmail || row.recipientName}</div>
                  </th>
                  <td>
                    <div className="ui-cell-user">
                      <Avatar
                        size="sm"
                        initials={initialsOf(name)}
                        tone={toneFor(name)}
                        src={row.createdByAvatar ?? undefined}
                      />
                      <span>{name}</span>
                    </div>
                  </td>
                  <td>
                    <StatusBadge status={row.status ?? ''} kind={kind} t={t} />
                  </td>
                  <td>
                    {requests ? (
                      t(`auth.${row.authMode ?? 'None'}`)
                    ) : (
                      <div className="ui-cell-meter">
                        {row.viewsUsed}/{row.maxViews}
                        <Meter used={row.viewsUsed ?? 0} max={row.maxViews ?? 1} />
                      </div>
                    )}
                  </td>
                  <td>
                    {row.closedAt ? (
                      <span className="ui-muted">{closedText(row.closedAt, t, timeZone)}</span>
                    ) : (
                      dayAndTime(row.expiresAt ?? '', timeZone)
                    )}
                  </td>
                  <td>
                    <Menu
                      wide
                      label={t('list.rowActions', { name: title })}
                      trigger={
                        <Button
                          variant="ghost"
                          size="sm"
                          icon
                          aria-label={t('list.rowActions', { name: title })}
                        >
                          <IconMore />
                        </Button>
                      }
                    >
                      <LinkMenuItems kind={kind} link={row} inList onAction={setAction} />
                    </Menu>
                  </td>
                </tr>
              )
            })}
      </tbody>
    </Table>
  )

  return (
    <Page>
      <PageHead
        title={t(`list.${kind}.title`)}
        desc={t(`list.${kind}.desc`)}
        actions={
          <>
            {canCreate ? (
              <Button variant="secondary" onClick={() => setPicking(true)}>
                <IconCopy />
                {t('list.useTemplate')}
              </Button>
            ) : null}
            {createButton}
          </>
        }
      />

      {nothingYet ? (
        <TableWrap>
          <Table>
            <thead>
              <tr>
                {columns.slice(0, -1).map((column) => (
                  <Th key={column}>{t(`list.cols.${column}`)}</Th>
                ))}
              </tr>
            </thead>
          </Table>
          <EmptyState
            icon={requests ? <IconKey /> : <IconSend />}
            title={t(`list.${kind}.emptyTitle`)}
            text={t(`list.${kind}.emptyText`)}
            actions={
              <>
                {hasPermission(me, 'credential_templates.manage') ? (
                  <Button
                    variant="secondary"
                    onClick={() => void navigate({ to: '/admin/credentials/templates' })}
                  >
                    {t('list.viewTemplates')}
                  </Button>
                ) : null}
                {createButton}
              </>
            }
          />
        </TableWrap>
      ) : (
        <>
          <Toolbar>
            <Segmented
              label={t('list.filterByStatus')}
              value={tab}
              onChange={(value) => update({ tab: value === 'all' ? undefined : value })}
              items={TABS[kind].map((key) => ({
                value: key as string,
                label: t(`list.tabs.${key}`),
                count: countOf(key),
              }))}
            />
            <span className="ui-input-wrap ui-search ui-spacer">
              <IconSearch />
              <Input
                type="search"
                aria-label={t('list.searchLabel')}
                placeholder={t('list.searchPlaceholder')}
                value={text}
                onChange={(e) => setText(e.target.value)}
              />
            </span>
            <Menu
              label={t('list.creator')}
              trigger={
                <Button
                  variant="secondary"
                  aria-label={search.creator ? t('list.filterActive', { count: 1 }) : undefined}
                >
                  <IconFilter />
                  {t('list.filter')}
                  {search.creator ? <span className="ui-btn__count">1</span> : null}
                </Button>
              }
            >
              <MenuItem onSelect={() => update({ creator: undefined })}>{t('list.anyone')}</MenuItem>
              {creators.map((c) => (
                <MenuItem key={c.id} onSelect={() => update({ creator: c.id })}>
                  {c.name}
                </MenuItem>
              ))}
            </Menu>
          </Toolbar>

          {creator ? (
            <FilterBar label={t('list.filtering')}>
              <Tag onRemove={() => update({ creator: undefined })} removeLabel={t('list.removeCreator')}>
                {t('list.creatorTag', { name: creator.name })}
              </Tag>
              <Button variant="ghost" size="sm" onClick={clear}>
                {t('list.clear')}
              </Button>
            </FilterBar>
          ) : null}

          {list.isError ? (
            <EmptyState
              tone="danger"
              icon={<IconSearchOff />}
              title={t('list.errorTitle')}
              text={t('list.errorText')}
              actions={
                <Button variant="secondary" onClick={() => void list.refetch()}>
                  {t('list.retry')}
                </Button>
              }
            />
          ) : (
            <TableWrap>
              {table}
              {!list.isPending && rows.length === 0 ? (
                <EmptyState
                  icon={<IconSearchOff />}
                  title={t('list.noMatchTitle')}
                  text={t('list.noMatchText', { count: counts?.all ?? 0 })}
                  actions={
                    <Button variant="secondary" onClick={clear}>
                      {t('list.clear')}
                    </Button>
                  }
                />
              ) : null}
            </TableWrap>
          )}

          {rows.length > 0 ? (
            <PagerBar
              summary={
                <Trans
                  t={t}
                  i18nKey="list.showing"
                  values={{
                    from: (page - 1) * PAGE_SIZE + 1,
                    to: (page - 1) * PAGE_SIZE + rows.length,
                    total,
                  }}
                  components={{ 1: <strong />, 3: <strong /> }}
                />
              }
            >
              <Pager
                page={page}
                totalPages={totalPages}
                onPage={(next) => update({ page: next })}
                labels={{ nav: t('pager.nav'), prev: t('pager.prev'), next: t('pager.next') }}
              />
            </PagerBar>
          ) : null}
        </>
      )}

      <LinkDialogs kind={kind} action={action} onClose={() => setAction(null)} />
      {picking ? (
        <TemplatePicker
          kind={kind}
          onClose={() => setPicking(false)}
          onPick={(template) =>
            void navigate({
              to: `/admin/credentials/${kind}/new`,
              search: { template: template.id } as never,
            })
          }
        />
      ) : null}
    </Page>
  )
}
