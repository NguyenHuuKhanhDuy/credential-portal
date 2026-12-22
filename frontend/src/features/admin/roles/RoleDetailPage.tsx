import { useQueryClient } from '@tanstack/react-query'
import { useNavigate, useParams } from '@tanstack/react-router'
import { useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useDetailCrumb } from '@/app/detailCrumb'
import { ApiError } from '@/shared/api/errors'
import {
  putApiRolesId,
  useGetApiPermissions,
  useGetApiRoles,
  useGetApiRolesId,
  useGetApiRolesIdHistory,
  useGetApiRolesIdMembers,
} from '@/shared/api/generated/endpoints/roles/roles'
import type { RoleDetail } from '@/shared/api/generated/models'
import { hasPermission, reloadMe, useAuth } from '@/shared/auth/authStore'
import { errorText, formatDateTime, formatRelative } from '@/shared/i18n'
import { AppLink } from '@/shared/lib/AppLink'
import { Badge, Button, initialsOf, InputWithIcon, Segmented, Switch, toneFor } from '@/shared/ui/controls'
import { CellUser, Table, TableWrap, Th } from '@/shared/ui/data'
import { useUnsavedChanges, type Change } from '@/shared/ui/UnsavedBar'
import { mergeDraft } from '@/shared/realtime/merge'
import { StaleAlert } from '@/shared/realtime/StaleAlert'
import { isStaleError, useRecordSync } from '@/shared/realtime/useRecordSync'
import { Alert, EmptyState, useToast } from '@/shared/ui/feedback'
import {
  IconChevronLeft,
  IconCopy,
  IconEdit,
  IconLock,
  IconMore,
  IconSearch,
  IconStar,
  IconTrash,
} from '@/shared/ui/icons'
import { Page, Toolbar } from '@/shared/ui/layout'
import { Menu, MenuItem, MenuSeparator } from '@/shared/ui/overlays'
import { PermissionMatrix, type Grants } from './PermissionMatrix'
import { useGrants } from '../useGrants'
import { Reason } from '@/shared/ui/listbox'
import { useRoleActions } from './RoleActions'

type Tab = 'permissions' | 'members' | 'history'

function toGrants(role: RoleDetail | undefined): Grants {
  return new Map((role?.permissions ?? []).map((p) => [p.code ?? '', p.scope ?? null]))
}

/** The grants as plain form values, so that each permission merges on its own. */
function toValues(grants: Grants): Record<string, unknown> {
  return Object.fromEntries([...grants].map(([code, scope]) => [code, scope ?? true]))
}

function fromValues(values: Record<string, unknown>): Grants {
  return new Map(
    Object.entries(values).map(([code, scope]) => [code, scope === true ? null : (scope as string)]),
  )
}

function countChanges(draft: Grants, saved: Grants): { total: number; added: number; removed: number } {
  let total = 0
  let added = 0
  let removed = 0
  new Set([...draft.keys(), ...saved.keys()]).forEach((code) => {
    if (draft.has(code) && !saved.has(code)) {
      added += 1
      total += 1
    } else if (!draft.has(code) && saved.has(code)) {
      removed += 1
      total += 1
    } else if (draft.get(code) !== saved.get(code)) {
      total += 1
    }
  })
  return { total, added, removed }
}

export function RoleDetailPage() {
  const { t } = useTranslation('admin')
  const { me } = useAuth()
  const toast = useToast()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const { roleId } = useParams({ strict: false }) as { roleId: string }
  const canManage = hasPermission(me, 'roles.manage')
  const [tab, setTab] = useState<Tab>('permissions')
  const [permQuery, setPermQuery] = useState('')
  const [grantedOnly, setGrantedOnly] = useState(false)
  const [saving, setSaving] = useState(false)

  const list = useGetApiRoles()
  const roles = list.data?.data.data ?? []
  const current = roleId
  const detail = useGetApiRolesId(current ?? '', { query: { enabled: !!current } })
  const role = detail.data?.data.data
  useDetailCrumb(role?.name, '/admin/roles', t('roles.pageTitle'))
  const catalog = useGetApiPermissions()
  const groups = catalog.data?.data.data ?? []
  const history = useGetApiRolesIdHistory(
    current ?? '',
    { Limit: 50 },
    { query: { enabled: !!current && tab === 'history' } },
  )
  const members = useGetApiRolesIdMembers(
    current ?? '',
    { Limit: 50 },
    { query: { enabled: !!current && tab === 'members' } },
  )

  const [draft, setDraft] = useState<Grants>(new Map())
  const server = useMemo(
    () =>
      role
        ? {
            values: toValues(toGrants(role)),
            version: role.version,
            by: role.versionedBy,
            at: role.versionedAt,
          }
        : null,
    [role],
  )
  const sync = useRecordSync({
    type: 'role',
    id: current,
    server,
    draft: toValues(draft),
    apply: (values) => setDraft(fromValues(values)),
    refetch: () => queryClient.invalidateQueries({ queryKey: detail.queryKey }),
    saving,
  })
  const saved = useMemo(() => fromValues(sync.base), [sync.base])
  const overlap =
    sync.stale && server ? Object.keys(mergeDraft(sync.base, server.values, toValues(draft)).conflicts) : []

  const diffCount = countChanges(draft, saved)
  const { t: tc } = useTranslation()
  const permissionTitles = new Map(
    groups.flatMap((group) => group.permissions ?? []).map((p) => [p.code ?? '', p.title ?? p.code ?? '']),
  )
  const stateText = (code: string, grants: Grants) => {
    if (!grants.has(code)) {
      return tc('unsaved.off')
    }
    const scope = grants.get(code)
    return scope ? t(`roles.scopes.${scope}`) : tc('unsaved.on')
  }
  const conflictNames = Object.keys(sync.conflicts)
    .filter((code) => sync.conflictFor(code))
    .map((code) => permissionTitles.get(code) ?? code)
  const changes: Change[] = []
  new Set([...draft.keys(), ...saved.keys()]).forEach((code) => {
    if (draft.get(code) === saved.get(code) && draft.has(code) === saved.has(code)) {
      return
    }
    changes.push({
      id: `perm-${code}`,
      label: permissionTitles.get(code) ?? code,
      from: stateText(code, saved),
      to: stateText(code, draft),
    })
  })
  const grants = useGrants()
  // A role with more than the caller holds is view only; the system role already is for everyone.
  const higher = !!role && !role.isSystem && !grants.canAssign(role.id)
  const beyondRole = !!role && !grants.canAssign(role.id)
  const missingTitles = higher
    ? (role?.permissions ?? [])
        .filter((p) => {
          const code = p.code ?? ''
          return !grants.canGrant(code) || (!!p.scope && grants.beyondScope(code, p.scope))
        })
        .map((p) => permissionTitles.get(p.code ?? '') ?? p.code ?? '')
    : []
  const missingNames =
    missingTitles.length > 1
      ? `${missingTitles.slice(0, -1).join(', ')}${t('grants.and')}${missingTitles[missingTitles.length - 1]}`
      : (missingTitles[0] ?? '')
  const locked = !canManage || !!role?.isSystem || higher
  const canEditRole = !!role && !role.isSystem
  const canMakeDefault = !!role && !role.isDefault && !role.requiresTwoFactor
  // The default role is always offered for deletion so the dialog can explain why it is blocked.
  const canDeleteRole = !!role && (!role.isSystem || !!role.isDefault)

  const refresh = async () => {
    // Every role detail can change (default flag, member counts), not only the open one.
    await queryClient.invalidateQueries({
      predicate: (q) =>
        typeof q.queryKey[0] === 'string' &&
        (q.queryKey[0].startsWith('/api/roles') || q.queryKey[0].startsWith('/me/grants')),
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
      void afterDelete()
    },
  })
  const asListItem = role ? { ...role, permissionCount: role.permissions?.length ?? 0 } : null

  const save = async (): Promise<boolean> => {
    if (!role?.id) {
      return false
    }
    setSaving(true)
    try {
      await putApiRolesId(role.id, {
        name: role.name,
        description: role.description ?? null,
        permissions: [...draft.entries()].map(([code, scope]) => ({ code, scope })),
        version: sync.version,
      })
      toast.show({ tone: 'success', title: t('roles.save.done') })
      await refresh()
      await reloadMe()
      sync.accept()
      return true
    } catch (e) {
      if (isStaleError(e)) {
        await refresh()
        return false
      }
      const message =
        e instanceof ApiError && e.code === 'SELF_LOCKOUT'
          ? t('roles.selfLockout')
          : e instanceof ApiError
            ? errorText(e.code, e.message)
            : errorText('NETWORK')
      toast.show({ tone: 'danger', title: t('roles.save.failed'), text: message })
      return false
    } finally {
      setSaving(false)
    }
  }

  const { bar } = useUnsavedChanges({
    changes,
    onSave: save,
    onDiscard: sync.discard,
    saving,
    saveDisabled: !!sync.stale,
    disabled: locked,
    diff: (
      <>
        <span className="ui-savebar__diff ui-status-text--success">+{diffCount.added}</span>
        <span className="ui-savebar__diff ui-status-text--danger">−{diffCount.removed}</span>
      </>
    ),
    meta: sync.stale
      ? `· ${t('realtime:stale.saveBlocked')}`
      : t('roles.save.meta', { members: role?.memberCount ?? 0 }).trim(),
    saveLabel: t('roles.save.submit'),
    discardLabel: t('roles.save.discard'),
  })

  const afterDelete = async () => {
    await refresh()
    void navigate({ to: '/admin/roles' })
  }

  const grantedCount = [...draft.keys()].length
  const totalCount = groups.reduce((sum, g) => sum + (g.permissions?.length ?? 0), 0)

  const meta = role
    ? [
        role.audience === 'both' ? t('roles.site.both') : t('roles.site.staff'),
        t('roles.memberCount', { count: role.memberCount ?? 0 }),
      ].join(' · ') +
      (role.updatedAt
        ? t(role.updatedByName ? 'roles.updatedBy' : 'roles.updatedOnly', {
            when: formatRelative(role.updatedAt),
            who: role.updatedByName,
          })
        : '')
    : ''

  return (
    <Page>
      {!role ? (
        detail.isError ? (
          <EmptyState
            title={t('roles.loadFailed')}
            actions={
              <AppLink to="/admin/roles" className="ui-btn ui-btn--secondary">
                {t('roles.backToList')}
              </AppLink>
            }
          />
        ) : null
      ) : (
        <>
          <div className="ui-page-head ui-page-head--top">
            <AppLink
              to="/admin/roles"
              className="ui-btn ui-btn--secondary ui-btn--icon"
              aria-label={t('roles.backToList')}
            >
              <IconChevronLeft />
            </AppLink>
            <span className={`ui-role__mark ui-tint-${role.tint ?? 1}`}>{role.mark}</span>
            <div>
              <div className="ui-title-row">
                <h1 className="ui-page-title">{role.name}</h1>
              </div>
              {role.description ? <p className="ui-page-desc">{role.description}</p> : null}
              <p className="ui-meta">{meta}</p>
            </div>
            {higher ? (
              <div className="ui-toolbar ui-spacer">
                <Badge tone="outline">{t('viewOnly')}</Badge>
              </div>
            ) : canManage && !beyondRole ? (
              <div className="ui-toolbar ui-spacer">
                <Button variant="secondary" onClick={() => actions.clone(role.id ?? '')}>
                  <IconCopy />
                  {t('roles.clone')}
                </Button>
                {canEditRole || canMakeDefault || canDeleteRole ? (
                  <Menu
                    trigger={
                      <Button variant="secondary" icon aria-label={t('roles.more')}>
                        <IconMore />
                      </Button>
                    }
                  >
                    {canEditRole ? (
                      <MenuItem icon={<IconEdit />} onSelect={() => void actions.edit(role.id ?? '')}>
                        {t('roles.rename')}
                      </MenuItem>
                    ) : null}
                    {canMakeDefault ? (
                      <MenuItem icon={<IconStar />} onSelect={() => void actions.makeDefault(role.id ?? '')}>
                        {t('roles.makeDefault')}
                      </MenuItem>
                    ) : null}
                    {canDeleteRole ? (
                      <>
                        <MenuSeparator />
                        <MenuItem
                          danger
                          icon={<IconTrash />}
                          onSelect={() => {
                            if (asListItem) {
                              actions.remove(asListItem)
                            }
                          }}
                        >
                          {t('roles.delete')}
                        </MenuItem>
                      </>
                    ) : null}
                  </Menu>
                ) : null}
              </div>
            ) : null}
          </div>
          {higher ? (
            <Alert
              tone="info"
              icon={<IconLock />}
              title={t('grants.roleTitle', { count: missingTitles.length })}
            >
              {t('grants.roleText', { names: missingNames })}
            </Alert>
          ) : null}
          {sync.stale ? (
            <StaleAlert
              stale={sync.stale}
              what="role"
              text={t(overlap.length > 0 ? 'realtime:stale.roleOverlap' : 'realtime:stale.roleKept', {
                count: diffCount.total,
                overlap: overlap.length,
              })}
              onLoad={sync.load}
              actions={
                <Button variant="ghost" size="sm" onClick={() => setTab('history')}>
                  {t('realtime:stale.seeTheirs')}
                </Button>
              }
            />
          ) : null}
          {!sync.stale && conflictNames.length > 0 ? (
            <Alert tone="warning" title={t('realtime:stale.roleConflictTitle')}>
              {t('realtime:stale.roleConflictText', { names: conflictNames.join(', ') })}
            </Alert>
          ) : null}
          <Toolbar>
            <Segmented<Tab>
              mode="tabs"
              label={t('roles.detailTabs')}
              value={tab}
              onChange={setTab}
              items={[
                {
                  value: 'permissions',
                  label: t('roles.tabs.permissions'),
                  count: `${grantedCount}/${totalCount}`,
                },
                { value: 'members', label: t('roles.tabs.members'), count: role.memberCount ?? 0 },
                { value: 'history', label: t('roles.tabs.history') },
              ]}
            />
            {tab === 'permissions' ? (
              <>
                <div className="ui-input-wrap ui-search ui-search--sm ui-spacer">
                  <InputWithIcon
                    icon={<IconSearch />}
                    wrapClassName=""
                    aria-label={t('roles.searchPermLabel')}
                    placeholder={t('roles.searchPerm')}
                    value={permQuery}
                    onChange={(e) => setPermQuery(e.target.value)}
                  />
                </div>
                <label className="ui-choice ui-title-row">
                  <Switch checked={grantedOnly} onChange={(e) => setGrantedOnly(e.target.checked)} />
                  <span className="ui-label">{t('roles.grantedOnly')}</span>
                </label>
                {grants.restricted && !locked ? <Reason>{t('grants.permLegend')}</Reason> : null}
              </>
            ) : null}
          </Toolbar>

          {tab === 'permissions' ? (
            <>
              {role.isSystem ? (
                grantedCount === totalCount ? (
                  <Alert tone="info" title={t('roles.systemAlertTitle')}>
                    {t('roles.systemAlertText')}
                  </Alert>
                ) : (
                  <Alert tone="info" title={t('roles.systemFixedTitle')}>
                    {t('roles.systemFixedText')}
                  </Alert>
                )
              ) : null}
              {role.audience === 'staff' && !locked ? (
                <Alert tone="info" title={t('roles.staffOnlyTitle')}>
                  {t('roles.staffOnlyText')}
                </Alert>
              ) : null}
              <PermissionMatrix
                key={role.id}
                collapsed={!!role.isSystem}
                query={permQuery}
                grantedOnly={grantedOnly}
                groups={groups}
                draft={draft}
                saved={saved}
                locked={locked}
                higher={higher}
                staffOnly={role.audience === 'staff'}
                onChange={setDraft}
              />
              {bar}
            </>
          ) : null}

          {tab === 'members' ? (
            (members.data?.data.data ?? []).length === 0 ? (
              <EmptyState title={t('roles.members.empty')} />
            ) : (
              <TableWrap>
                <Table wide>
                  <thead>
                    <tr>
                      <Th width={50}>{t('roles.members.cols.user')}</Th>
                      <Th width={25}>{t('roles.members.cols.department')}</Th>
                      <Th width={25}>{t('roles.members.cols.status')}</Th>
                    </tr>
                  </thead>
                  <tbody>
                    {members.data?.data.data?.map((m) => (
                      <tr key={m.id}>
                        <th scope="row">
                          <CellUser
                            name={m.fullName ?? ''}
                            sub={m.email ?? ''}
                            initials={initialsOf(m.fullName ?? '')}
                            tone={toneFor(m.id ?? '')}
                          />
                        </th>
                        <td>{m.department ?? ''}</td>
                        <td>
                          <Badge
                            dot
                            tone={
                              m.status === 'Active' ? 'success' : m.status === 'Locked' ? 'danger' : 'warning'
                            }
                          >
                            {t(`users.status.${m.status ?? 'Active'}`)}
                          </Badge>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </Table>
              </TableWrap>
            )
          ) : null}

          {tab === 'history' ? (
            (history.data?.data.data ?? []).length === 0 ? (
              <EmptyState title={t('roles.history.empty')} text={t('roles.history.text')} />
            ) : (
              <TableWrap>
                <Table wide>
                  <thead>
                    <tr>
                      <Th width={22}>{t('roles.history.cols.time')}</Th>
                      <Th width={25}>{t('roles.history.cols.actor')}</Th>
                      <Th width={53}>{t('roles.history.cols.change')}</Th>
                    </tr>
                  </thead>
                  <tbody>
                    {history.data?.data.data?.map((item) => (
                      <tr key={item.id}>
                        <td className="ui-muted">{item.at ? formatDateTime(item.at) : ''}</td>
                        <td>{item.actorName}</td>
                        <td>
                          {t(`roles.history.summary.${item.summary ?? ''}`, {
                            defaultValue: item.summary ?? '',
                          })}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </Table>
              </TableWrap>
            )
          ) : null}
        </>
      )}

      {actions.dialogs}
    </Page>
  )
}
