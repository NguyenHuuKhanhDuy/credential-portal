import { useQueryClient } from '@tanstack/react-query'
import { useDetailCrumb } from '@/app/detailCrumb'
import { useNavigate, useParams } from '@tanstack/react-router'
import { useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import {
  useGetApiDepartmentsIdMembers,
  useGetApiDepartmentsId,
  useGetApiDepartmentsTree,
} from '@/shared/api/generated/endpoints/departments/departments'
import { hasPermission, useAuth } from '@/shared/auth/authStore'
import { AppLink } from '@/shared/lib/AppLink'
import {
  Avatar,
  Badge,
  Button,
  Checkbox,
  initialsOf,
  InputWithIcon,
  Segmented,
  Skeleton,
  Switch,
  toneFor,
} from '@/shared/ui/controls'
import { Table, TableWrap, Th } from '@/shared/ui/data'
import { BulkBar } from '@/shared/ui/domain'
import { EmptyState, Pager, PagerBar, useToast } from '@/shared/ui/feedback'
import {
  IconBuilding,
  IconChevronLeft,
  IconEdit,
  IconMore,
  IconPlus,
  IconSearch,
  IconTrash,
  IconUserPlus,
  IconX,
} from '@/shared/ui/icons'
import { Page, Toolbar } from '@/shared/ui/layout'
import { Menu, MenuItem, MenuSeparator } from '@/shared/ui/overlays'
import { useDepartmentActions } from './DepartmentActions'
import { markOf, tintOf } from './marks'
import { AddMembersDialog, MoveMembersDialog } from './MemberDialogs'

const PAGE_SIZE = 6
type Tab = 'members' | 'children'

/** Keyed by id so tab, search and selection start fresh for every department. */
export function DepartmentDetailPage() {
  const { departmentId } = useParams({ strict: false }) as { departmentId: string }
  return <DepartmentDetail key={departmentId} departmentId={departmentId} />
}

function DepartmentDetail({ departmentId }: { departmentId: string }) {
  const { t } = useTranslation('admin')
  const { me } = useAuth()
  const toast = useToast()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const canManage = hasPermission(me, 'departments.manage')
  const [tab, setTab] = useState<Tab>('members')
  const [query, setQuery] = useState('')
  const [includeChildren, setIncludeChildren] = useState(true)
  const [page, setPage] = useState(1)
  const [selected, setSelected] = useState<Map<string, string>>(new Map())
  const [moving, setMoving] = useState(false)
  const [adding, setAdding] = useState(false)

  const detail = useGetApiDepartmentsId(departmentId)
  const department = detail.data?.data.data
  const tree = useGetApiDepartmentsTree()
  const nodes = useMemo(() => tree.data?.data.data?.items ?? [], [tree.data])
  const node = nodes.find((n) => n.id === departmentId)
  useDetailCrumb(department?.name, '/admin/departments', t('departments.pageTitle'))
  const members = useGetApiDepartmentsIdMembers(departmentId, {
    search: query.trim() || undefined,
    includeChildren,
    Page: page,
    Limit: PAGE_SIZE,
  })
  const rows = members.data?.data.data ?? []
  const total = members.data?.data.paging?.totalItem ?? 0
  const totalPages = Math.max(1, members.data?.data.paging?.totalPage ?? 1)
  const children = nodes.filter((n) => n.parentId === departmentId)

  const refresh = async () => {
    await queryClient.invalidateQueries({
      predicate: (q) =>
        typeof q.queryKey[0] === 'string' &&
        (q.queryKey[0].startsWith('/api/departments') || q.queryKey[0].startsWith('/api/users')),
    })
  }

  const actions = useDepartmentActions({
    nodes,
    refresh,
    onSaved: () => undefined,
    onDeleted: () => {
      void navigate({ to: '/admin/departments' })
    },
  })

  const pageIds = rows.map((r) => r.id ?? '')
  const allOnPage = pageIds.length > 0 && pageIds.every((id) => selected.has(id))
  const someOnPage = pageIds.some((id) => selected.has(id))
  const mixed = someOnPage && !allOnPage

  const toggleRow = (id: string, name: string) => {
    const next = new Map(selected)
    if (next.has(id)) {
      next.delete(id)
    } else {
      next.set(id, name)
    }
    setSelected(next)
  }

  const togglePage = () => {
    const next = new Map(selected)
    for (const r of rows) {
      if (allOnPage) {
        next.delete(r.id ?? '')
      } else {
        next.set(r.id ?? '', r.fullName ?? '')
      }
    }
    setSelected(next)
  }

  const moved = (count: number, targetName: string) => {
    toast.show({ tone: 'success', title: t('departments.move.done', { count, name: targetName }) })
    setSelected(new Map())
    void refresh()
  }

  const from = total === 0 ? 0 : (page - 1) * PAGE_SIZE + 1
  const to = Math.min(page * PAGE_SIZE, total)

  const meta = department
    ? [
        department.parentName
          ? t('departments.meta.child', { parent: department.parentName })
          : t('departments.meta.root'),
        department.headName
          ? t('departments.meta.head', { name: department.headName })
          : t('departments.meta.noHead'),
        (department.childCount ?? 0) > 0
          ? t('departments.meta.withChildren', {
              count: department.memberCount ?? 0,
              children: department.childCount,
            })
          : t('departments.meta.members', { count: department.memberCount ?? 0 }),
      ].join(' · ')
    : ''

  return (
    <Page>
      {!department ? (
        detail.isError ? (
          <EmptyState
            icon={<IconBuilding />}
            title={t('departments.loadFailed')}
            actions={
              <AppLink to="/admin/departments" className="ui-btn ui-btn--secondary">
                {t('departments.backToList')}
              </AppLink>
            }
          />
        ) : null
      ) : (
        <>
          <div className="ui-page-head ui-page-head--top">
            <AppLink
              to="/admin/departments"
              className="ui-btn ui-btn--secondary ui-btn--icon"
              aria-label={t('departments.backToList')}
            >
              <IconChevronLeft />
            </AppLink>
            <span className={`ui-role__mark ui-tint-${tintOf(department)}`}>{markOf(department)}</span>
            <div>
              <div className="ui-title-row">
                <h1 className="ui-page-title">{department.name}</h1>
                <Badge tone="outline">{department.code}</Badge>
              </div>
              {department.description ? <p className="ui-page-desc">{department.description}</p> : null}
              <p className="ui-meta">{meta}</p>
            </div>
            {canManage && node ? (
              <div className="ui-toolbar ui-spacer">
                <Button variant="secondary" onClick={() => void actions.edit(department.id ?? '')}>
                  <IconEdit />
                  {t('departments.edit')}
                </Button>
                <Menu
                  trigger={
                    <Button variant="secondary" icon aria-label={t('departments.more')}>
                      <IconMore />
                    </Button>
                  }
                >
                  {(department.depth ?? 1) < 3 ? (
                    <MenuItem icon={<IconPlus />} onSelect={() => actions.create(department.id ?? '')}>
                      {t('departments.menu.addChild')}
                    </MenuItem>
                  ) : null}
                  <MenuSeparator />
                  <MenuItem danger icon={<IconTrash />} onSelect={() => actions.remove(node)}>
                    {t('departments.menu.delete')}
                  </MenuItem>
                </Menu>
              </div>
            ) : !canManage ? (
              <div className="ui-toolbar ui-spacer">
                <Badge tone="outline">{t('viewOnly')}</Badge>
              </div>
            ) : null}
          </div>

          <Toolbar>
            <Segmented<Tab>
              mode="tabs"
              label={t('departments.tabsLabel')}
              value={tab}
              onChange={setTab}
              items={[
                {
                  value: 'members',
                  label: t('departments.tabs.members'),
                  count: department.memberCount ?? 0,
                },
                {
                  value: 'children',
                  label: t('departments.tabs.children'),
                  count: department.childCount ?? 0,
                },
              ]}
            />
            {tab === 'members' ? (
              <>
                <div className="ui-input-wrap ui-search ui-search--sm ui-spacer">
                  <InputWithIcon
                    icon={<IconSearch />}
                    wrapClassName=""
                    aria-label={t('departments.searchMembersLabel')}
                    placeholder={t('departments.searchMembers')}
                    value={query}
                    onChange={(e) => {
                      setQuery(e.target.value)
                      setPage(1)
                      setSelected(new Map())
                    }}
                  />
                </div>
                <label className="ui-choice ui-title-row">
                  <Switch
                    checked={includeChildren}
                    onChange={(e) => {
                      setIncludeChildren(e.target.checked)
                      setPage(1)
                      setSelected(new Map())
                    }}
                  />
                  <span className="ui-label">{t('departments.includeChildren')}</span>
                </label>
                {canManage ? (
                  <Button variant="secondary" onClick={() => setAdding(true)}>
                    <IconUserPlus />
                    {t('departments.addMembers')}
                  </Button>
                ) : null}
              </>
            ) : null}
          </Toolbar>

          {tab === 'members' ? (
            <>
              {selected.size > 0 && canManage ? (
                <BulkBar
                  label={t('departments.bulkLabel')}
                  summary={
                    <span
                      dangerouslySetInnerHTML={{
                        __html: t('departments.selected', { count: selected.size }),
                      }}
                    />
                  }
                >
                  <div className="ui-toolbar ui-toolbar--tight ui-spacer">
                    <Button variant="secondary" size="sm" onClick={() => setMoving(true)}>
                      {t('departments.moveSelected')}
                    </Button>
                    <Button variant="ghost" size="sm" onClick={() => setSelected(new Map())}>
                      <IconX />
                      {t('departments.clearSelection')}
                    </Button>
                  </div>
                </BulkBar>
              ) : null}
              <TableWrap>
                <Table>
                  <thead>
                    <tr>
                      {canManage ? (
                        <Th width={5}>
                          <Checkbox
                            mixed={mixed}
                            checked={allOnPage}
                            disabled={rows.length === 0}
                            aria-label={
                              mixed ? t('departments.selectAllPartial') : t('departments.selectAll')
                            }
                            onChange={togglePage}
                          />
                        </Th>
                      ) : null}
                      <Th width={43}>{t('departments.memberCols.member')}</Th>
                      <Th width={20}>{t('departments.memberCols.role')}</Th>
                      <Th width={32}>{t('departments.memberCols.department')}</Th>
                    </tr>
                  </thead>
                  {members.isLoading ? (
                    <tbody>
                      {Array.from({ length: PAGE_SIZE }, (_, i) => (
                        <tr key={i}>
                          <td colSpan={canManage ? 4 : 3}>
                            <Skeleton width="100%" />
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  ) : rows.length === 0 ? null : (
                    <tbody>
                      {rows.map((m) => (
                        <tr key={m.id} aria-selected={selected.has(m.id ?? '') || undefined}>
                          {canManage ? (
                            <td>
                              <Checkbox
                                checked={selected.has(m.id ?? '')}
                                aria-label={t('departments.selectRow', { name: m.fullName })}
                                onChange={() => toggleRow(m.id ?? '', m.fullName ?? '')}
                              />
                            </td>
                          ) : null}
                          <th scope="row">
                            <div className="ui-cell-user">
                              <Avatar initials={initialsOf(m.fullName ?? '')} tone={toneFor(m.id ?? '')} />
                              <div>
                                <div className="ui-cell-user__name">
                                  <AppLink
                                    to="/admin/users/$userId"
                                    params={{ userId: m.id ?? '' }}
                                    className="ui-cell-link"
                                  >
                                    {m.fullName}
                                  </AppLink>
                                  {m.isHead ? (
                                    <span className="ui-cell-user__badges">
                                      <Badge tone="outline" small>
                                        {t('departments.headBadge')}
                                      </Badge>
                                    </span>
                                  ) : null}
                                </div>
                                <div className="ui-cell-user__sub">{m.email}</div>
                              </div>
                            </div>
                          </th>
                          <td>
                            {(m.roles ?? []).length > 0 ? (
                              <Badge>{(m.roles ?? [])[0]}</Badge>
                            ) : (
                              <span className="ui-muted">{t('departments.noRole')}</span>
                            )}
                          </td>
                          <td>{m.department}</td>
                        </tr>
                      ))}
                    </tbody>
                  )}
                </Table>
                {members.isSuccess && rows.length === 0 ? (
                  <EmptyState
                    icon={<IconSearch />}
                    title={
                      query.trim() ? t('departments.noMemberMatch.title') : t('departments.noMembers.title')
                    }
                    text={
                      query.trim() ? t('departments.noMemberMatch.text') : t('departments.noMembers.text')
                    }
                  />
                ) : null}
              </TableWrap>
              <PagerBar
                summary={
                  <span
                    dangerouslySetInnerHTML={{ __html: t('departments.showingMembers', { from, to, total }) }}
                  />
                }
              >
                <Pager
                  page={page}
                  totalPages={totalPages}
                  onPage={setPage}
                  labels={{
                    nav: t('departments.pager.nav'),
                    prev: t('departments.pager.prev'),
                    next: t('departments.pager.next'),
                  }}
                />
              </PagerBar>
            </>
          ) : (
            <TableWrap>
              <Table>
                <thead>
                  <tr>
                    <Th width={50}>{t('departments.childCols.name')}</Th>
                    <Th width={30}>{t('departments.childCols.head')}</Th>
                    <Th width={20} num>
                      {t('departments.childCols.members')}
                    </Th>
                  </tr>
                </thead>
                {children.length === 0 ? null : (
                  <tbody>
                    {children.map((c) => (
                      <tr key={c.id}>
                        <th scope="row">
                          <div className="ui-cell-user__name">
                            <AppLink
                              to="/admin/departments/$departmentId"
                              params={{ departmentId: c.id ?? '' }}
                              className="ui-cell-link"
                            >
                              {c.name}
                            </AppLink>
                          </div>
                          <div className="ui-cell-user__sub ui-mono">{c.code}</div>
                        </th>
                        <td>{c.headName ?? <span className="ui-muted">{t('departments.noHead')}</span>}</td>
                        <td className="ui-num">{c.memberCount ?? 0}</td>
                      </tr>
                    ))}
                  </tbody>
                )}
              </Table>
              {children.length === 0 ? (
                <EmptyState
                  icon={<IconBuilding />}
                  title={t('departments.noChildren.title')}
                  text={t('departments.noChildren.text')}
                  actions={
                    canManage && (department.depth ?? 1) < 3 ? (
                      <Button variant="primary" onClick={() => actions.create(department.id ?? '')}>
                        <IconPlus />
                        {t('departments.menu.addChild')}
                      </Button>
                    ) : undefined
                  }
                />
              ) : null}
            </TableWrap>
          )}
        </>
      )}
      <MoveMembersDialog
        open={moving}
        members={[...selected].map(([id, name]) => ({ id, name }))}
        nodes={nodes}
        onClose={() => setMoving(false)}
        onDone={moved}
      />
      {node ? (
        <AddMembersDialog
          open={adding}
          department={node}
          nodes={nodes}
          onClose={() => setAdding(false)}
          onDone={moved}
        />
      ) : null}
      {actions.dialogs}
    </Page>
  )
}
