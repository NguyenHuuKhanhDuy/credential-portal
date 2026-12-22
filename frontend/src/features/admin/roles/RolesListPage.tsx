import { useQueryClient } from '@tanstack/react-query'
import { useNavigate } from '@tanstack/react-router'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useGetApiPermissions, useGetApiRoles } from '@/shared/api/generated/endpoints/roles/roles'
import type { RoleListItem } from '@/shared/api/generated/models'
import { hasPermission, useAuth } from '@/shared/auth/authStore'
import { formatRelative } from '@/shared/i18n'
import { cn } from '@/shared/lib/cn'
import { AppLink } from '@/shared/lib/AppLink'
import { fold } from '@/shared/lib/fold'
import { Badge, Button, InputWithIcon, Progress } from '@/shared/ui/controls'
import { Table, TableWrap, Th } from '@/shared/ui/data'
import { EmptyState, Pager, PagerBar } from '@/shared/ui/feedback'
import { IconCopy, IconEdit, IconMore, IconPlus, IconSearch, IconStar, IconTrash } from '@/shared/ui/icons'
import { Page, PageHead, Toolbar } from '@/shared/ui/layout'
import { Menu, MenuItem, MenuSeparator } from '@/shared/ui/overlays'
import { useRoleActions } from './RoleActions'
import { useGrants } from '../useGrants'

const PAGE_SIZE = 10

export function RolesListPage() {
  const { t } = useTranslation('admin')
  const { me } = useAuth()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const canManage = hasPermission(me, 'roles.manage')
  const grants = useGrants()
  const [query, setQuery] = useState('')
  const [page, setPage] = useState(1)

  const list = useGetApiRoles()
  const roles = list.data?.data.data ?? []
  const catalog = useGetApiPermissions()
  const totalPermissions = (catalog.data?.data.data ?? []).reduce(
    (sum, g) => sum + (g.permissions?.length ?? 0),
    0,
  )

  const refresh = async () => {
    await queryClient.invalidateQueries({
      predicate: (q) => typeof q.queryKey[0] === 'string' && q.queryKey[0].startsWith('/api/roles'),
    })
  }

  const actions = useRoleActions({
    roles,
    refresh,
    onSaved: (id, created) => {
      void refresh().then(() => {
        if (id && created) {
          void navigate({ to: '/admin/roles/$roleId', params: { roleId: id } })
        }
      })
    },
    onDeleted: () => {
      void refresh()
    },
  })

  const needle = fold(query.trim())
  const filtered = needle ? roles.filter((r) => fold(r.name ?? '').includes(needle)) : roles
  const totalPages = Math.max(1, Math.ceil(filtered.length / PAGE_SIZE))
  const current = Math.min(page, totalPages)
  const rows = filtered.slice((current - 1) * PAGE_SIZE, current * PAGE_SIZE)
  const from = filtered.length === 0 ? 0 : (current - 1) * PAGE_SIZE + 1
  const to = Math.min(current * PAGE_SIZE, filtered.length)
  const noMatch = list.isSuccess && needle !== '' && filtered.length === 0

  const rowMenu = (r: RoleListItem) => {
    const canEdit = !r.isSystem
    const canMakeDefault = !r.isDefault && !r.requiresTwoFactor
    const canDelete = !r.isSystem || !!r.isDefault
    return (
      <Menu
        trigger={
          <Button variant="ghost" size="sm" icon aria-label={t('roles.rowActions', { name: r.name })}>
            <IconMore />
          </Button>
        }
      >
        {canEdit ? (
          <MenuItem icon={<IconEdit />} onSelect={() => void actions.edit(r.id ?? '')}>
            {t('roles.rename')}
          </MenuItem>
        ) : null}
        <MenuItem icon={<IconCopy />} onSelect={() => actions.clone(r.id ?? '')}>
          {t('roles.clone')}
        </MenuItem>
        {canMakeDefault ? (
          <MenuItem icon={<IconStar />} onSelect={() => void actions.makeDefault(r.id ?? '')}>
            {t('roles.makeDefault')}
          </MenuItem>
        ) : null}
        {canDelete ? (
          <>
            <MenuSeparator />
            <MenuItem danger icon={<IconTrash />} onSelect={() => actions.remove(r)}>
              {t('roles.delete')}
            </MenuItem>
          </>
        ) : null}
      </Menu>
    )
  }

  return (
    <Page>
      <PageHead
        title={t('roles.pageTitle')}
        desc={t('roles.pageDesc')}
        actions={
          canManage ? (
            <Button variant="primary" onClick={() => actions.create()}>
              <IconPlus />
              {t('roles.create')}
            </Button>
          ) : undefined
        }
      />
      <Toolbar>
        <div className="ui-input-wrap ui-search">
          <InputWithIcon
            icon={<IconSearch />}
            wrapClassName=""
            aria-label={t('roles.searchRoleLabel')}
            placeholder={t('roles.searchRole')}
            value={query}
            onChange={(e) => {
              setQuery(e.target.value)
              setPage(1)
            }}
          />
        </div>
      </Toolbar>

      <TableWrap>
        <Table>
          <thead>
            <tr>
              <Th width={38}>{t('roles.cols.role')}</Th>
              <Th width={16}>{t('roles.cols.site')}</Th>
              <Th width={11} num>
                {t('roles.cols.members')}
              </Th>
              <Th width={15}>{t('roles.cols.granted')}</Th>
              <Th width={14}>{t('roles.cols.updated')}</Th>
              <Th width={6}>
                <span className="ui-sr-only">{t('roles.cols.actions')}</span>
              </Th>
            </tr>
          </thead>
          {noMatch ? null : (
            <tbody>
              {rows.map((r) => {
                const granted = r.permissionCount ?? 0
                const percent = totalPermissions > 0 ? (granted / totalPermissions) * 100 : 0
                return (
                  <tr key={r.id}>
                    <th scope="row">
                      <div className="ui-cell-user">
                        <span className={cn('ui-role__mark', `ui-tint-${r.tint ?? 1}`)}>{r.mark}</span>
                        <div>
                          <div className="ui-cell-user__name">
                            <AppLink
                              to="/admin/roles/$roleId"
                              params={{ roleId: r.id ?? '' }}
                              className="ui-cell-link"
                            >
                              {r.name}
                            </AppLink>
                            {r.isSystem || r.isDefault ? (
                              <span className="ui-cell-user__badges">
                                {r.isSystem ? (
                                  <Badge tone="outline" small>
                                    {t('roles.system')}
                                  </Badge>
                                ) : null}
                                {r.isDefault ? (
                                  <Badge tone="outline" small>
                                    {t('roles.defaultBadge')}
                                  </Badge>
                                ) : null}
                              </span>
                            ) : null}
                          </div>
                          {r.description ? <div className="ui-cell-user__sub">{r.description}</div> : null}
                        </div>
                      </div>
                    </th>
                    <td>
                      {r.audience === 'both' ? (
                        <Badge tone="primary">{t('roles.site.both')}</Badge>
                      ) : (
                        <Badge>{t('roles.site.staff')}</Badge>
                      )}
                    </td>
                    <td className="ui-num">{r.memberCount ?? 0}</td>
                    <td>
                      <div className="ui-cell-meter">
                        {granted}/{totalPermissions}
                        <Progress percent={percent} />
                      </div>
                    </td>
                    <td className="ui-muted">{formatRelative(r.updatedAt)}</td>
                    <td>{canManage && grants.canAssign(r.id) ? rowMenu(r) : null}</td>
                  </tr>
                )
              })}
            </tbody>
          )}
        </Table>
        {noMatch ? (
          <EmptyState
            icon={<IconSearch />}
            title={t('roles.empty.title', { query: query.trim() })}
            text={t('roles.empty.text')}
            actions={
              <>
                <Button variant="secondary" onClick={() => setQuery('')}>
                  {t('roles.empty.clear')}
                </Button>
                {canManage ? (
                  <Button variant="primary" onClick={() => actions.create(query.trim())}>
                    <IconPlus />
                    {t('roles.empty.createNamed', { name: query.trim() })}
                  </Button>
                ) : null}
              </>
            }
          />
        ) : null}
      </TableWrap>

      {noMatch ? (
        <PagerBar
          summary={
            <span dangerouslySetInnerHTML={{ __html: t('roles.noResults', { total: roles.length }) }} />
          }
        />
      ) : (
        <PagerBar
          summary={
            <span
              dangerouslySetInnerHTML={{ __html: t('roles.showing', { from, to, total: filtered.length }) }}
            />
          }
        >
          <Pager
            page={current}
            totalPages={totalPages}
            onPage={setPage}
            labels={{ nav: t('users.pager.nav'), prev: t('users.pager.prev'), next: t('users.pager.next') }}
          />
        </PagerBar>
      )}
      {actions.dialogs}
    </Page>
  )
}
