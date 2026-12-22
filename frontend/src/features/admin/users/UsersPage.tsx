import { useQueries, useQueryClient } from '@tanstack/react-query'
import { useNavigate, useSearch } from '@tanstack/react-router'
import {
  columnSizingFeature,
  createColumnHelper,
  flexRender,
  tableFeatures,
  useTable,
} from '@tanstack/react-table'
import { useEffect, useMemo, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { AppLink } from '@/shared/lib/AppLink'
import {
  deleteApiUsersIdInvitation,
  getApiUsers,
  postApiUsersIdResendInvite,
  postApiUsersIdResetCredentials,
  postApiUsersLock,
  useGetApiUsers,
} from '@/shared/api/generated/endpoints/users/users'
import { useGetApiDepartments } from '@/shared/api/generated/endpoints/departments/departments'
import { useGetApiRoles } from '@/shared/api/generated/endpoints/roles/roles'
import { UserStatus, type UserListItem } from '@/shared/api/generated/models'
import { ApiError } from '@/shared/api/errors'
import { hasPermission, useAuth } from '@/shared/auth/authStore'
import { errorText, formatRelative } from '@/shared/i18n'
import { Badge, Button, Checkbox, initialsOf, Segmented, Skeleton, Tag, toneFor } from '@/shared/ui/controls'
import { CellUser, FilterBar, StatusText, Table, TableWrap, Th } from '@/shared/ui/data'
import { BulkBar } from '@/shared/ui/domain'
import { Alert, EmptyState, Pager, PagerBar, useToast } from '@/shared/ui/feedback'
import { IconDownload, IconPlus, IconSearch, IconX } from '@/shared/ui/icons'
import { Page, PageHead, Toolbar } from '@/shared/ui/layout'
import { ConfirmDialog } from '@/shared/ui/overlays'
import { firstName } from './EditProfileDialog'
import { BulkRoleDialog, type BulkRoleResult, type BulkSkipped } from './BulkRoleDialog'
import { ExportUsersDialog } from './ExportUsersDialog'
import { InviteDialog } from './InviteDialog'
import { LockDialog, type LockResult, type LockTarget } from './LockDialog'
import { RowEditDialog, RowRoleDialog } from './RowDialogs'
import { rowMenuHasActions, UserRowMenu } from './UserRowMenu'
import {
  conditionCount,
  filtersFromSearch,
  listParams,
  moreBody,
  NO_FILTERS,
  searchFromFilters,
  UsersFilterPopover,
  type FilterSearch,
} from './UsersFilter'

const PAGE_SIZE = 8
type StatusTab = 'all' | 'active' | 'pending' | 'locked'
const TAB_STATUS: Record<StatusTab, UserStatus | undefined> = {
  all: undefined,
  active: UserStatus.Active,
  pending: UserStatus.Pending,
  locked: UserStatus.Locked,
}

// Column widths (size) are percentages of the table; the row model itself comes from the server.
const tableDefaults = tableFeatures({ columnSizingFeature })

export function UsersPage() {
  const { t } = useTranslation('admin')
  const { me } = useAuth()
  const toast = useToast()
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const search = useSearch({ from: '/admin/users' })
  const tab: StatusTab = search.status ?? 'all'
  const page = search.page ?? 1
  const [searchText, setSearchText] = useState(search.q ?? '')
  const [selected, setSelected] = useState<Set<string>>(new Set())
  const [inviteOpen, setInviteOpen] = useState(false)
  const [roleFor, setRoleFor] = useState<UserListItem[] | null>(null)
  const [exportOpen, setExportOpen] = useState(false)
  const [exportPeople, setExportPeople] = useState<{ id: string; name: string }[]>([])
  const [notice, setNotice] = useState<{ title: string; items: BulkSkipped[] } | null>(null)
  const known = useRef(new Map<string, UserListItem>())
  const [lockFor, setLockFor] = useState<LockTarget | null>(null)
  const [editId, setEditId] = useState<string | null>(null)
  const [roleId, setRoleId] = useState<string | null>(null)
  const [unlockFor, setUnlockFor] = useState<{ id: string; name: string } | null>(null)
  const [revokeFor, setRevokeFor] = useState<{ id: string; name: string } | null>(null)

  const canInvite = hasPermission(me, 'users.invite')
  const canLock = hasPermission(me, 'users.lock')
  const canAssign = hasPermission(me, 'users.assign_role')
  const canExport = hasPermission(me, 'users.export')
  const canReset = hasPermission(me, 'users.reset_credentials')
  const canEdit = hasPermission(me, 'users.edit')
  const readOnly = !(canInvite || canEdit || canAssign || canLock || canReset)
  const canBulk = canAssign || canLock || canExport

  const roles = useGetApiRoles({ query: { enabled: hasPermission(me, 'roles.view') } })
  const departments = useGetApiDepartments()
  const roleList = roles.data?.data.data ?? []
  const departmentList = departments.data?.data.data ?? []

  const update = (patch: Partial<{ q: string; status: StatusTab; page: number }> & FilterSearch) => {
    void navigate({
      to: '/admin/users',
      search: (prev: Record<string, unknown>) => ({ ...prev, page: 1, ...patch }) as never,
      replace: true,
    })
  }

  useEffect(() => {
    const handle = setTimeout(() => {
      if ((search.q ?? '') !== searchText.trim()) {
        update({ q: searchText.trim() || undefined })
      }
    }, 300)
    return () => clearTimeout(handle)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [searchText])

  const filters = filtersFromSearch(search)
  const base = { Search: search.q, ...listParams(filters) }
  const list = useGetApiUsers(
    { ...base, Status: TAB_STATUS[tab], Page: page, Limit: PAGE_SIZE, Sort: 'name' },
    { query: { placeholderData: (prev) => prev } },
  )
  const rows: UserListItem[] = list.data?.data.data ?? []
  useEffect(() => {
    for (const row of list.data?.data.data ?? []) {
      if (row.id) {
        known.current.set(row.id, row)
      }
    }
  }, [list.data])
  const total = list.data?.data.paging?.totalItem ?? 0
  const totalPages = Math.max(1, list.data?.data.paging?.totalPage ?? 1)

  const counts = useQueries({
    queries: (['all', 'active', 'pending', 'locked'] as StatusTab[]).map((key) => ({
      queryKey: ['users-count', key, base],
      queryFn: async () =>
        (await getApiUsers({ ...base, Status: TAB_STATUS[key], Page: 1, Limit: 1 })).data.paging?.totalItem ??
        0,
    })),
  })

  const refresh = async () => {
    await queryClient.invalidateQueries({ queryKey: ['users-count'] })
    await list.refetch()
  }

  const pageIds = rows.map((r) => r.id ?? '')
  const pageSelected = pageIds.filter((id) => selected.has(id)).length
  const allOnPage = rows.length > 0 && pageSelected === rows.length
  const mixed = pageSelected > 0 && !allOnPage

  const toggleRow = (id: string) => {
    const next = new Set(selected)
    if (next.has(id)) next.delete(id)
    else next.add(id)
    setSelected(next)
  }
  const togglePage = () => {
    const next = new Set(selected)
    pageIds.forEach((id) => (allOnPage ? next.delete(id) : next.add(id)))
    setSelected(next)
  }

  /** Walks every page of the current filter so "Select all N" covers rows that are not on screen. */
  const selectAllMatching = async () => {
    const ids = new Set<string>()
    for (let p = 1; p <= totalPages; p += 1) {
      const result = await getApiUsers({
        ...base,
        Status: TAB_STATUS[tab],
        Page: p,
        Limit: 100,
        Sort: 'name',
      })
      result.data.data?.forEach((u) => {
        if (u.id) {
          ids.add(u.id)
          known.current.set(u.id, u)
        }
      })
    }
    setSelected(ids)
  }

  const openExport = () => {
    setExportPeople([...selected].map((id) => ({ id, name: known.current.get(id)?.fullName ?? '' })))
    setExportOpen(true)
  }

  const peopleOf = (ids: string[]): UserListItem[] => {
    const people: UserListItem[] = []
    for (const id of ids) {
      const person = known.current.get(id)
      if (person) {
        people.push(person)
      }
    }
    return people
  }

  /** Works out who a lock would really reach, so the dialog can say who is skipped and why before anything happens. */
  const lockTargetFor = (ids: string[]): LockTarget => lockTargetOfPeople(peopleOf(ids))

  const lockTargetOfPeople = (people: UserListItem[]): LockTarget => {
    const lockable: UserListItem[] = []
    const skipped: BulkSkipped[] = []
    for (const person of people) {
      const name = person.fullName ?? ''
      const first = firstName(name)
      if (person.id === me?.id) {
        skipped.push({
          id: person.id ?? '',
          name,
          reason: t('users.lockDialog.skipSelf'),
          resultReason: t('users.lockDialog.resultSelf'),
        })
      } else if (person.canManage === false) {
        skipped.push({
          id: person.id ?? '',
          name,
          reason: t('grants.lockSkipBeyond', { role: person.roles?.[0]?.name ?? '' }),
          resultReason: t('grants.lockResultBeyond'),
          beyond: true,
        })
      } else if (person.status === UserStatus.Pending) {
        skipped.push({
          id: person.id ?? '',
          name,
          reason: t('users.lockDialog.skipPending', { first }),
          resultReason: t('users.lockDialog.resultPending'),
          pending: true,
        })
      } else if (person.status === UserStatus.Locked) {
        skipped.push({
          id: person.id ?? '',
          name,
          reason: t('users.lockDialog.skipLocked'),
          resultReason: t('users.lockDialog.resultLocked'),
        })
      } else {
        lockable.push(person)
      }
    }
    return {
      ids: lockable.map((p) => p.id ?? ''),
      total: people.length,
      names: lockable.map((p) => p.fullName ?? ''),
      skipped,
    }
  }

  const afterLock = async (result: LockResult) => {
    setSelected(new Set())
    if (result.skipped.length > 0) {
      setNotice({
        title: t('users.bulkResult.lockTitle', {
          ok: result.locked,
          total: result.locked + result.skipped.length,
          skipped: result.skipped.length,
        }),
        items: result.skipped,
      })
    }
    await refresh()
  }

  const afterRole = async (result: BulkRoleResult) => {
    setSelected(new Set())
    if (result.skipped.length === 0) {
      toast.show({
        tone: 'success',
        title: t('users.bulkResult.roleDone', { count: result.changed, role: result.roleName }),
        text:
          result.needTwoFactor.length > 0
            ? t('users.bulkResult.roleTwoFactor', { names: result.needTwoFactor.join(', ') })
            : undefined,
        actionLabel: t('users.bulkResult.auditLink'),
        onAction: () => void navigate({ to: '/admin/audit' }),
      })
    } else {
      setNotice({
        title: t('users.bulkResult.roleTitle', {
          ok: result.changed,
          total: result.changed + result.skipped.length,
          skipped: result.skipped.length,
        }),
        items: result.skipped,
      })
    }
    await refresh()
  }

  const runUnlock = async (ids: string[]) => {
    try {
      const res = await postApiUsersLock({ userIds: ids, locked: false })
      const unlocked = res.data.data?.changed ?? ids.length
      toast.show({ tone: 'success', title: t('users.unlockToast', { count: unlocked }) })
      setSelected(new Set())
      await refresh()
    } catch (error) {
      toast.show({
        tone: 'danger',
        title: error instanceof ApiError ? errorText(error.code, error.message) : errorText('NETWORK'),
      })
    }
  }

  const resend = async (id: string) => {
    try {
      await postApiUsersIdResendInvite(id)
      toast.show({ tone: 'success', title: t('users.resendToast') })
    } catch (error) {
      toast.show({
        tone: 'danger',
        title: error instanceof ApiError ? errorText(error.code, error.message) : errorText('NETWORK'),
      })
    }
  }

  const sendReset = async (id: string, name: string) => {
    try {
      await postApiUsersIdResetCredentials(id, { resetPassword: true, resetTwoFactor: false })
      toast.show({ tone: 'success', title: t('users.menu.resetSent', { name }) })
    } catch (error) {
      toast.show({
        tone: 'danger',
        title: error instanceof ApiError ? errorText(error.code, error.message) : errorText('NETWORK'),
      })
    }
  }

  const confirmUnlock = async () => {
    if (unlockFor) {
      await runUnlock([unlockFor.id])
      setUnlockFor(null)
    }
  }

  const confirmRevoke = async () => {
    if (!revokeFor) {
      return
    }
    try {
      await deleteApiUsersIdInvitation(revokeFor.id)
      toast.show({ tone: 'success', title: t('users.menu.revoked', { name: revokeFor.name }) })
      setRevokeFor(null)
      await refresh()
    } catch (error) {
      toast.show({
        tone: 'danger',
        title: error instanceof ApiError ? errorText(error.code, error.message) : errorText('NETWORK'),
      })
    }
  }

  const chosenRoles = roleList.filter((r) => filters.roles.includes(r.id ?? '')).map((r) => r.name)
  const departmentName = departmentList.find((d) => d.id === filters.dept)?.name
  const filtering = conditionCount(filters) > 0
  const isFiltered = filtering || !!search.q || tab !== 'all'
  const from = total === 0 ? 0 : (page - 1) * PAGE_SIZE + 1
  const to = Math.min(total, page * PAGE_SIZE)
  const selectedIds = useMemo(() => [...selected], [selected])
  const selectedRows = rows.filter((r) => r.id && selected.has(r.id))
  const anySelectedLocked = selectedRows.some((r) => r.status === UserStatus.Locked)

  const columns = useMemo(() => {
    const helper = createColumnHelper<typeof tableDefaults, UserListItem>()
    const selectColumn = helper.display({
      id: 'select',
      size: 4,
      header: () => (
        <Checkbox
          mixed={mixed}
          checked={allOnPage}
          disabled={rows.length === 0}
          aria-label={mixed ? t('users.selectAllPartial') : t('users.selectAll')}
          onChange={togglePage}
        />
      ),
      cell: ({ row }) => (
        <Checkbox
          checked={selected.has(row.original.id ?? '')}
          aria-label={t('users.selectRow', { name: row.original.fullName ?? '' })}
          onChange={() => toggleRow(row.original.id ?? '')}
        />
      ),
    })
    return helper.columns([
      ...(canBulk ? [selectColumn] : []),
      helper.display({
        id: 'user',
        size: 29,
        header: () => t('users.cols.user'),
        cell: ({ row }) => (
          <CellUser
            name={row.original.fullName ?? ''}
            sub={row.original.email ?? ''}
            initials={initialsOf(row.original.fullName ?? '')}
            tone={toneFor(row.original.id ?? '')}
            pending={row.original.status === UserStatus.Pending}
            href={{ to: '/admin/users/$userId', params: { userId: row.original.id ?? '' } }}
          />
        ),
      }),
      helper.display({
        id: 'role',
        size: 14,
        header: () => t('users.cols.role'),
        cell: ({ row }) => (
          <>
            {row.original.roles?.map((role, i) => (
              <Badge key={role.id} tone={i === 0 && role.tint === 1 ? 'primary' : undefined}>
                {role.name}
              </Badge>
            ))}
          </>
        ),
      }),
      helper.display({
        id: 'department',
        size: 13,
        header: () => t('users.cols.department'),
        cell: ({ row }) => <>{row.original.department ?? ''}</>,
      }),
      helper.display({
        id: 'status',
        size: 14,
        header: () => t('users.cols.status'),
        cell: ({ row }) => {
          const status = row.original.status
          return (
            <Badge
              dot
              tone={
                status === UserStatus.Pending
                  ? 'warning'
                  : status === UserStatus.Locked
                    ? 'danger'
                    : 'success'
              }
            >
              {t(`users.status.${status ?? 'Active'}`)}
            </Badge>
          )
        },
      }),
      helper.display({
        id: 'lastActive',
        size: 14,
        header: () => t('users.cols.lastActive'),
        cell: ({ row }) => {
          const user = row.original
          if (user.status === UserStatus.Pending) {
            return canInvite ? (
              <button
                type="button"
                className="ui-link"
                aria-disabled={user.canManage === false || undefined}
                onClick={user.canManage === false ? undefined : () => void resend(user.id ?? '')}
              >
                {t('users.resend')}
              </button>
            ) : (
              <>{t('users.never')}</>
            )
          }
          return <>{formatRelative(user.lastActiveAt, t('users.never'))}</>
        },
      }),
      helper.display({
        id: 'twoFactor',
        size: 7,
        header: () => t('users.cols.twoFactor'),
        cell: ({ row }) =>
          row.original.status === UserStatus.Pending ? (
            <span className="ui-muted">{t('users.never')}</span>
          ) : (
            <StatusText tone={row.original.twoFactorEnabled ? 'success' : 'warning'}>
              {row.original.twoFactorEnabled ? t('users.on') : t('users.off')}
            </StatusText>
          ),
      }),
      helper.display({
        id: 'actions',
        size: 5,
        header: () => <span className="ui-sr-only">{t('users.cols.actions')}</span>,
        cell: ({ row }) => {
          const user = row.original
          const id = user.id ?? ''
          const name = user.fullName ?? ''
          const can = { edit: canEdit, assign: canAssign, invite: canInvite, reset: canReset, lock: canLock }
          if (!rowMenuHasActions(user, id === me?.id, can)) {
            return null
          }
          return (
            <UserRowMenu
              user={user}
              isSelf={id === me?.id}
              can={can}
              actions={{
                onOpen: () => void navigate({ to: '/admin/users/$userId', params: { userId: id } }),
                onEdit: () => setEditId(id),
                onRole: () => setRoleId(id),
                onSendReset: () => void sendReset(id, name),
                onLock: () => setLockFor(lockTargetOfPeople([user])),
                onUnlock: () => setUnlockFor({ id, name }),
                onResend: () => void resend(id),
                onRevoke: () => setRevokeFor({ id, name }),
              }}
            />
          )
        },
      }),
    ])
    // The cell renderers close over page state that changes on every render, so the definitions are rebuilt with it.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [rows, selected, mixed, allOnPage, canInvite, canAssign, canLock, canReset, canEdit, canBulk, me?.id, t])

  // Data is fetched, sorted and paged on the server; the table only maps rows to cells.
  const table = useTable<typeof tableDefaults, UserListItem>({
    features: tableDefaults,
    columns,
    data: rows,
    getRowId: (row) => row.id ?? '',
  })

  const tabItems = (['all', 'active', 'pending', 'locked'] as StatusTab[]).map((key, i) => ({
    value: key,
    label: t(`users.tabs.${key}`),
    count: counts[i]?.data ?? 0,
  }))

  return (
    <Page>
      <PageHead
        title={t('users.title')}
        desc={t('users.desc')}
        actions={
          <>
            {canExport ? (
              <Button variant="secondary" onClick={openExport}>
                <IconDownload />
                {t('users.exportCsv')}
              </Button>
            ) : null}
            {canInvite ? (
              <Button variant="primary" onClick={() => setInviteOpen(true)}>
                <IconPlus />
                {t('users.invite')}
              </Button>
            ) : null}
            {readOnly ? <Badge tone="outline">{t('viewOnly')}</Badge> : null}
          </>
        }
      />

      {notice ? (
        <Alert
          tone="warning"
          title={notice.title}
          actions={
            <Button
              variant="ghost"
              size="sm"
              icon
              aria-label={t('users.bulkResult.close')}
              onClick={() => setNotice(null)}
            >
              <IconX />
            </Button>
          }
        >
          {notice.items.map((item) => (
            <span key={item.id}>
              {t('users.bulkResult.item', { name: item.name, reason: item.resultReason ?? item.reason })}{' '}
              {item.pending ? (
                <AppLink to="/admin/users/$userId" params={{ userId: item.id }} className="ui-link">
                  {t('users.bulkResult.open', { first: firstName(item.name) })}
                </AppLink>
              ) : null}{' '}
            </span>
          ))}
        </Alert>
      ) : null}

      {selected.size > 0 ? (
        <BulkBar
          label={t('users.bulk.label')}
          summary={
            <span dangerouslySetInnerHTML={{ __html: t('users.bulk.selected', { count: selected.size }) }} />
          }
        >
          {selected.size < total ? (
            <Button variant="ghost" size="sm" link onClick={() => void selectAllMatching()}>
              {t('users.bulk.selectAllN', { total })}
            </Button>
          ) : null}
          <Toolbar tight className="ui-spacer">
            {canAssign ? (
              <Button variant="secondary" size="sm" onClick={() => setRoleFor(peopleOf(selectedIds))}>
                {t('users.bulk.changeRole')}
              </Button>
            ) : null}
            {canLock ? (
              <Button
                variant="secondary"
                size="sm"
                onClick={() =>
                  anySelectedLocked && selectedRows.every((r) => r.status === UserStatus.Locked)
                    ? void runUnlock(selectedIds)
                    : setLockFor(lockTargetFor(selectedIds))
                }
              >
                {anySelectedLocked && selectedRows.every((r) => r.status === UserStatus.Locked)
                  ? t('users.bulk.unlock')
                  : t('users.bulk.lock')}
              </Button>
            ) : null}
            {canExport ? (
              <Button variant="secondary" size="sm" onClick={openExport}>
                <IconDownload />
                {t('users.bulk.export')}
              </Button>
            ) : null}
            <Button
              variant="ghost"
              size="sm"
              aria-label={t('users.bulk.clear')}
              onClick={() => setSelected(new Set())}
            >
              <IconX />
              {t('users.bulk.clear')}
            </Button>
          </Toolbar>
        </BulkBar>
      ) : (
        <>
          <Toolbar>
            <Segmented<StatusTab>
              mode="tabs"
              label={t('users.statusFilter')}
              items={tabItems}
              value={tab}
              onChange={(value) => update({ status: value === 'all' ? undefined : value })}
            />
            <div className="ui-input-wrap ui-search ui-spacer">
              <IconSearch />
              <input
                className="ui-input"
                aria-label={t('users.searchLabel')}
                placeholder={t('users.searchPlaceholder')}
                value={searchText}
                onChange={(e) => setSearchText(e.target.value)}
              />
            </div>
            <UsersFilterPopover
              applied={filters}
              status={TAB_STATUS[tab]}
              search={search.q}
              roles={roleList}
              departments={departmentList}
              onApply={(next) => update({ ...searchFromFilters(NO_FILTERS), ...searchFromFilters(next) })}
            />
          </Toolbar>
          {filtering ? (
            <FilterBar label={t('users.filtering')}>
              {chosenRoles.length > 0 ? (
                <Tag onRemove={() => update({ role: undefined })} removeLabel={t('users.filter.removeRole')}>
                  {t('users.filter.chipRole', { names: chosenRoles.join(', ') })}
                </Tag>
              ) : null}
              {filters.dept ? (
                <Tag
                  onRemove={() => update({ dept: undefined, sub: undefined })}
                  removeLabel={t('users.filter.removeDepartment')}
                >
                  {t(filters.sub ? 'users.filter.chipDepartmentSub' : 'users.filter.chipDepartment', {
                    name: departmentName ?? '',
                  })}
                </Tag>
              ) : null}
              {filters.tfa ? (
                <Tag
                  onRemove={() => update({ tfa: undefined })}
                  removeLabel={t('users.filter.removeTwoFactor')}
                >
                  {t(`users.filter.chipTwoFactor.${filters.tfa}`)}
                </Tag>
              ) : null}
              {filters.active ? (
                <Tag
                  onRemove={() => update({ active: undefined })}
                  removeLabel={t('users.filter.removeLastActive')}
                >
                  {t(`users.filter.chipLastActive.${filters.active}`)}
                </Tag>
              ) : null}
              <Button variant="ghost" size="sm" onClick={() => update(searchFromFilters(NO_FILTERS))}>
                {t('users.clearFilters')}
              </Button>
            </FilterBar>
          ) : null}
        </>
      )}

      <TableWrap>
        <Table wide>
          <thead>
            {table.getHeaderGroups().map((group) => (
              <tr key={group.id}>
                {group.headers.map((header) => (
                  <Th key={header.id} width={header.column.columnDef.size}>
                    {flexRender(header.column.columnDef.header, header.getContext())}
                  </Th>
                ))}
              </tr>
            ))}
          </thead>
          {list.isPending ? (
            <tbody>
              {Array.from({ length: PAGE_SIZE }, (_, i) => (
                <tr key={i}>
                  <td colSpan={canBulk ? 8 : 7}>
                    <Skeleton width="100%" />
                  </td>
                </tr>
              ))}
            </tbody>
          ) : list.isError ? null : (
            <tbody>
              {table.getRowModel().rows.map((row) => {
                const id = row.original.id ?? ''
                return (
                  <tr key={row.id} aria-selected={selected.has(id) || undefined}>
                    {row.getAllCells().map((cell) =>
                      cell.column.id === 'user' ? (
                        <th key={cell.id} scope="row">
                          {flexRender(cell.column.columnDef.cell, cell.getContext())}
                        </th>
                      ) : (
                        <td
                          key={cell.id}
                          className={cell.column.id === 'lastActive' ? 'ui-muted' : undefined}
                        >
                          {flexRender(cell.column.columnDef.cell, cell.getContext())}
                        </td>
                      ),
                    )}
                  </tr>
                )
              })}
            </tbody>
          )}
        </Table>
        {list.isError ? (
          <EmptyState
            tone="danger"
            title={t('users.error.title')}
            text={t('users.error.text')}
            actions={
              <Button variant="secondary" onClick={() => void list.refetch()}>
                {t('users.error.retry')}
              </Button>
            }
          />
        ) : null}
        {!list.isPending && !list.isError && rows.length === 0 ? (
          <EmptyState
            title={isFiltered ? t('users.empty.title') : t('users.empty.none')}
            text={isFiltered ? t('users.empty.text') : t('users.empty.noneText')}
            actions={
              isFiltered ? (
                <Button
                  variant="secondary"
                  onClick={() => {
                    setSearchText('')
                    void navigate({ to: '/admin/users', search: {} as never })
                  }}
                >
                  {t('users.clearFilters')}
                </Button>
              ) : undefined
            }
          />
        ) : null}
      </TableWrap>

      {total > 0 ? (
        <PagerBar
          summary={<span dangerouslySetInnerHTML={{ __html: t('users.showing', { from, to, total }) }} />}
        >
          <Pager
            page={page}
            totalPages={totalPages}
            onPage={(p) => update({ page: p })}
            labels={{ nav: t('users.pager.nav'), prev: t('users.pager.prev'), next: t('users.pager.next') }}
          />
        </PagerBar>
      ) : !list.isPending && !list.isError ? (
        <PagerBar
          summary={
            <span
              dangerouslySetInnerHTML={{ __html: t('users.noResults', { total: counts[0]?.data ?? 0 }) }}
            />
          }
        />
      ) : null}

      <InviteDialog
        open={inviteOpen}
        onOpenChange={setInviteOpen}
        roles={roleList}
        departments={departmentList}
        onDone={refresh}
      />
      <RowEditDialog id={editId} onClose={() => setEditId(null)} onDone={refresh} />
      <RowRoleDialog id={roleId} roles={roleList} onClose={() => setRoleId(null)} onDone={refresh} />
      <ConfirmDialog
        open={unlockFor !== null}
        onOpenChange={(open) => {
          if (!open) {
            setUnlockFor(null)
          }
        }}
        title={t('users.menu.unlockTitle', { name: unlockFor?.name ?? '' })}
        description={t('users.menu.unlockDesc')}
        confirmLabel={t('users.menu.unlockConfirm')}
        cancelLabel={t('users.menu.cancel')}
        onConfirm={() => void confirmUnlock()}
      />
      <ConfirmDialog
        open={revokeFor !== null}
        onOpenChange={(open) => {
          if (!open) {
            setRevokeFor(null)
          }
        }}
        danger
        title={t('users.menu.revokeTitle', { name: revokeFor?.name ?? '' })}
        description={t('users.menu.revokeDesc')}
        confirmLabel={t('users.menu.revokeConfirm')}
        cancelLabel={t('users.menu.cancel')}
        onConfirm={() => void confirmRevoke()}
      />
      <BulkRoleDialog people={roleFor} roles={roleList} onClose={() => setRoleFor(null)} onDone={afterRole} />
      <ExportUsersDialog
        key={exportOpen ? 'open' : 'closed'}
        open={exportOpen}
        people={exportPeople}
        total={total}
        statusLabel={t(`users.tabs.${tab}`)}
        filter={{
          search: search.q,
          status: TAB_STATUS[tab],
          departmentId: filters.dept,
          more: moreBody(filters),
        }}
        onClose={() => setExportOpen(false)}
      />
      <LockDialog target={lockFor} onClose={() => setLockFor(null)} onDone={afterLock} />
    </Page>
  )
}
