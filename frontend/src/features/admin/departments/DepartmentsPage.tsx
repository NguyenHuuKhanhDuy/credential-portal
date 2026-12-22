import { useQueryClient } from '@tanstack/react-query'
import { useNavigate } from '@tanstack/react-router'
import { useMemo, useState, type KeyboardEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { useGetApiDepartmentsTree } from '@/shared/api/generated/endpoints/departments/departments'
import type { DepartmentNode } from '@/shared/api/generated/models'
import { downloadFile } from '@/shared/api/http'
import { hasPermission, useAuth } from '@/shared/auth/authStore'
import { AppLink } from '@/shared/lib/AppLink'
import { Avatar, Badge, Button, initialsOf, InputWithIcon, Skeleton, toneFor } from '@/shared/ui/controls'
import { TreeCell, TreeToggle } from '@/shared/ui/admin'
import { Table, TableWrap, Th } from '@/shared/ui/data'
import { EmptyState, Pager, PagerBar, useToast } from '@/shared/ui/feedback'
import {
  IconBuilding,
  IconDownload,
  IconEdit,
  IconMore,
  IconPlus,
  IconSearch,
  IconTrash,
} from '@/shared/ui/icons'
import { Page, PageHead, Toolbar } from '@/shared/ui/layout'
import { Menu, MenuItem, MenuSeparator } from '@/shared/ui/overlays'
import { useDepartmentActions } from './DepartmentActions'
import { pageOfRows, visibleRows } from './tree'

const SKELETON_ROWS = 6

/** Wraps the part of a name that matches the search so the hit is easy to spot. */
function Highlight({ text, query }: { text: string; query: string }) {
  const needle = query.trim()
  if (!needle) {
    return <>{text}</>
  }
  const index = text.toLowerCase().indexOf(needle.toLowerCase())
  if (index < 0) {
    return <>{text}</>
  }

  return (
    <>
      {text.slice(0, index)}
      <mark className="ui-mark">{text.slice(index, index + needle.length)}</mark>
      {text.slice(index + needle.length)}
    </>
  )
}

export function DepartmentsPage() {
  const { t } = useTranslation('admin')
  const { me } = useAuth()
  const toast = useToast()
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const canManage = hasPermission(me, 'departments.manage')
  const [query, setQuery] = useState('')
  const [page, setPage] = useState(1)
  // Ids the admin changed from the default (top level open). An id in `opened` is open, an id in `closed` is shut.
  const [opened, setOpened] = useState<Set<string>>(new Set())
  const [closed, setClosed] = useState<Set<string>>(new Set())

  const tree = useGetApiDepartmentsTree()
  const nodes = useMemo(() => tree.data?.data.data?.items ?? [], [tree.data])
  const unplaced = tree.data?.data.data?.unplaced ?? 0

  const expanded = useMemo(() => {
    const set = new Set<string>()
    for (const n of nodes) {
      const id = n.id ?? ''
      const byDefault = (n.depth ?? 1) === 1
      if ((byDefault && !closed.has(id)) || opened.has(id)) {
        set.add(id)
      }
    }
    return set
  }, [nodes, opened, closed])

  const refresh = async () => {
    await queryClient.invalidateQueries({
      predicate: (q) => typeof q.queryKey[0] === 'string' && q.queryKey[0].startsWith('/api/departments'),
    })
  }

  const actions = useDepartmentActions({
    nodes,
    refresh,
    onSaved: (id, created) => {
      if (created && id) {
        void navigate({ to: '/admin/departments/$departmentId', params: { departmentId: id } })
      }
    },
    onDeleted: () => undefined,
  })

  const rows = useMemo(() => visibleRows(nodes, expanded, query), [nodes, expanded, query])
  const paged = pageOfRows(rows, page)
  const current = Math.min(page, paged.totalPages)
  const withChildren = nodes.filter((n) => (n.childCount ?? 0) > 0)
  const allOpen = withChildren.length > 0 && withChildren.every((n) => expanded.has(n.id ?? ''))
  const searching = query.trim() !== ''
  const noMatch = tree.isSuccess && searching && rows.length === 0
  const empty = tree.isSuccess && nodes.length === 0

  const setOpen = (id: string, open: boolean) => {
    const nextOpened = new Set(opened)
    const nextClosed = new Set(closed)
    if (open) {
      nextOpened.add(id)
      nextClosed.delete(id)
    } else {
      nextOpened.delete(id)
      nextClosed.add(id)
    }
    setOpened(nextOpened)
    setClosed(nextClosed)
  }

  const toggleAll = () => {
    if (allOpen) {
      setOpened(new Set())
      setClosed(new Set(withChildren.map((n) => n.id ?? '')))
    } else {
      setClosed(new Set())
      setOpened(new Set(withChildren.map((n) => n.id ?? '')))
    }
  }

  // Treegrid keys: right arrow opens a branch, left arrow closes it.
  const onRowKey = (event: KeyboardEvent, node: DepartmentNode, open: boolean) => {
    if ((node.childCount ?? 0) === 0 || searching) {
      return
    }
    if (event.key === 'ArrowRight' && !open) {
      event.preventDefault()
      setOpen(node.id ?? '', true)
    } else if (event.key === 'ArrowLeft' && open) {
      event.preventDefault()
      setOpen(node.id ?? '', false)
    }
  }

  const exportCsv = async () => {
    try {
      await downloadFile('/api/departments/export', 'departments.csv')
    } catch {
      toast.show({ tone: 'danger', title: t('departments.exportFailed') })
    }
  }

  const rowMenu = (node: DepartmentNode) => (
    <Menu
      trigger={
        <Button variant="ghost" size="sm" icon aria-label={t('departments.rowActions', { name: node.name })}>
          <IconMore />
        </Button>
      }
    >
      <MenuItem
        icon={<IconBuilding />}
        onSelect={() =>
          void navigate({ to: '/admin/departments/$departmentId', params: { departmentId: node.id ?? '' } })
        }
      >
        {t('departments.menu.open')}
      </MenuItem>
      {canManage ? (
        <>
          <MenuItem icon={<IconEdit />} onSelect={() => void actions.edit(node.id ?? '')}>
            {t('departments.menu.edit')}
          </MenuItem>
          {(node.depth ?? 1) < 3 ? (
            <MenuItem icon={<IconPlus />} onSelect={() => actions.create(node.id ?? '')}>
              {t('departments.menu.addChild')}
            </MenuItem>
          ) : null}
          <MenuSeparator />
          <MenuItem danger icon={<IconTrash />} onSelect={() => actions.remove(node)}>
            {t('departments.menu.delete')}
          </MenuItem>
        </>
      ) : null}
    </Menu>
  )

  return (
    <Page>
      <PageHead
        title={t('departments.pageTitle')}
        desc={t('departments.pageDesc')}
        actions={
          <>
            <Button variant="secondary" onClick={() => void exportCsv()}>
              <IconDownload />
              {t('departments.exportCsv')}
            </Button>
            {canManage ? (
              <Button variant="primary" onClick={() => actions.create()}>
                <IconPlus />
                {t('departments.create')}
              </Button>
            ) : (
              <Badge tone="outline">{t('viewOnly')}</Badge>
            )}
          </>
        }
      />
      <Toolbar>
        <div className="ui-input-wrap ui-search">
          <InputWithIcon
            icon={<IconSearch />}
            wrapClassName=""
            aria-label={t('departments.searchLabel')}
            placeholder={t('departments.searchPlaceholder')}
            value={query}
            onChange={(e) => {
              setQuery(e.target.value)
              setPage(1)
            }}
          />
        </div>
        <Button
          variant="ghost"
          className="ui-spacer"
          onClick={toggleAll}
          disabled={withChildren.length === 0 || searching}
        >
          {allOpen ? t('departments.collapseAll') : t('departments.expandAll')}
        </Button>
      </Toolbar>

      <TableWrap>
        <Table>
          <thead>
            <tr>
              <Th width={44}>{t('departments.cols.name')}</Th>
              <Th width={26}>{t('departments.cols.head')}</Th>
              <Th width={11} num>
                {t('departments.cols.members')}
              </Th>
              <Th width={11} num>
                {t('departments.cols.children')}
              </Th>
              <Th width={8}>
                <span className="ui-sr-only">{t('departments.cols.actions')}</span>
              </Th>
            </tr>
          </thead>
          {tree.isLoading ? (
            <tbody>
              {Array.from({ length: SKELETON_ROWS }, (_, i) => (
                <tr key={i}>
                  <td colSpan={5}>
                    <Skeleton width="100%" />
                  </td>
                </tr>
              ))}
            </tbody>
          ) : noMatch || empty || tree.isError ? null : (
            <tbody>
              {paged.rows.map(({ node, open, match }) => {
                const hasChildren = (node.childCount ?? 0) > 0
                const level = (node.depth ?? 1) as 1 | 2 | 3
                return (
                  <tr key={node.id} onKeyDown={(e) => onRowKey(e, node, open)}>
                    <th scope="row">
                      <TreeCell
                        level={level}
                        toggle={
                          hasChildren ? (
                            <TreeToggle
                              expanded={open}
                              label={t(open ? 'departments.collapse' : 'departments.expand', {
                                name: node.name,
                              })}
                              disabled={searching}
                              onClick={() => setOpen(node.id ?? '', !open)}
                            />
                          ) : undefined
                        }
                      >
                        <div>
                          <div className="ui-cell-user__name">
                            <AppLink
                              to="/admin/departments/$departmentId"
                              params={{ departmentId: node.id ?? '' }}
                              className="ui-cell-link"
                            >
                              {match ? <Highlight text={node.name ?? ''} query={query} /> : node.name}
                            </AppLink>
                          </div>
                          <div className="ui-cell-user__sub ui-mono">
                            {match ? <Highlight text={node.code ?? ''} query={query} /> : node.code}
                          </div>
                        </div>
                      </TreeCell>
                    </th>
                    <td>
                      {node.headName ? (
                        <div className="ui-cell-user">
                          <Avatar
                            size="sm"
                            initials={initialsOf(node.headName)}
                            tone={toneFor(node.headId ?? '')}
                          />
                          <span>{node.headName}</span>
                        </div>
                      ) : (
                        <span className="ui-muted">{t('departments.noHead')}</span>
                      )}
                    </td>
                    <td className="ui-num">{node.memberCount ?? 0}</td>
                    <td className="ui-num">
                      {hasChildren ? node.childCount : <span className="ui-muted">—</span>}
                    </td>
                    <td>{canManage ? rowMenu(node) : null}</td>
                  </tr>
                )
              })}
            </tbody>
          )}
        </Table>
        {empty ? (
          <EmptyState
            icon={<IconBuilding />}
            title={t('departments.empty.title')}
            text={t('departments.empty.text')}
            actions={
              canManage ? (
                <Button variant="primary" onClick={() => actions.create()}>
                  <IconPlus />
                  {t('departments.create')}
                </Button>
              ) : undefined
            }
          />
        ) : null}
        {noMatch ? (
          <EmptyState
            icon={<IconSearch />}
            title={t('departments.noMatch.title', { query: query.trim() })}
            text={t('departments.noMatch.text')}
            actions={
              <Button variant="secondary" onClick={() => setQuery('')}>
                {t('departments.noMatch.clear')}
              </Button>
            }
          />
        ) : null}
      </TableWrap>

      {empty ? null : noMatch ? (
        <PagerBar
          summary={
            <span dangerouslySetInnerHTML={{ __html: t('departments.noResults', { total: nodes.length }) }} />
          }
        />
      ) : (
        <PagerBar
          summary={
            <span
              dangerouslySetInnerHTML={{
                __html: t('departments.showing', {
                  roots: nodes.filter((n) => !n.parentId).length,
                  total: nodes.length,
                  unplaced,
                }),
              }}
            />
          }
        >
          <Pager
            page={current}
            totalPages={paged.totalPages}
            onPage={setPage}
            labels={{
              nav: t('departments.pager.nav'),
              prev: t('departments.pager.prev'),
              next: t('departments.pager.next'),
            }}
          />
        </PagerBar>
      )}
      {actions.dialogs}
    </Page>
  )
}
