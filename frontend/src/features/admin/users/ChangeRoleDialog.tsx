import { useQueryClient } from '@tanstack/react-query'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import { putApiUsersIdRoles } from '@/shared/api/generated/endpoints/users/users'
import type { RoleListItem, UserDetail } from '@/shared/api/generated/models'
import { StaleAlert } from '@/shared/realtime/StaleAlert'
import { isStaleError, useRecordSync } from '@/shared/realtime/useRecordSync'
import { errorText } from '@/shared/i18n'
import { AppLink } from '@/shared/lib/AppLink'
import { cn } from '@/shared/lib/cn'
import { Badge, Button } from '@/shared/ui/controls'
import { OptionMark } from '@/shared/ui/domain'
import { Alert, useToast } from '@/shared/ui/feedback'
import { IconShield } from '@/shared/ui/icons'
import { Dialog } from '@/shared/ui/overlays'
import { Reason } from '@/shared/ui/listbox'
import { useGrants } from '../useGrants'
import { registerPendingWork } from '@/shared/lib/pendingWork'
import { firstName } from './EditProfileDialog'

/** Changes the one role of a person: pick a role, read what changes, then confirm. */
export function ChangeRoleDialog({
  user,
  roles,
  onClose,
  onDone,
}: {
  user: UserDetail | null
  roles: RoleListItem[]
  onClose: () => void
  onDone: () => Promise<void>
}) {
  return user ? (
    <ChangeRoleForm key={user.id} user={user} roles={roles} onClose={onClose} onDone={onDone} />
  ) : null
}

function ChangeRoleForm({
  user,
  roles,
  onClose,
  onDone,
}: {
  user: UserDetail
  roles: RoleListItem[]
  onClose: () => void
  onDone: () => Promise<void>
}) {
  const { t } = useTranslation('admin')
  const toast = useToast()
  const currentIds = (user.roles ?? []).map((r) => r.id ?? '')
  const current = roles.find((r) => r.id === currentIds[0])
  const [pickedId, setPickedId] = useState(currentIds[0] ?? '')
  const [busy, setBusy] = useState(false)
  const queryClient = useQueryClient()
  const sync = useRecordSync({
    type: 'user',
    id: user.id,
    server: {
      values: { pickedId: currentIds[0] ?? '' },
      version: user.version,
      by: user.versionedBy,
      at: user.versionedAt,
    },
    draft: { pickedId },
    apply: (values) => setPickedId(values.pickedId),
    refetch: () =>
      queryClient.invalidateQueries({
        predicate: (q) =>
          typeof q.queryKey[0] === 'string' && q.queryKey[0].startsWith(`/api/users/${user.id}`),
      }),
    saving: busy,
  })
  const picked = roles.find((r) => r.id === pickedId)
  const grants = useGrants()
  const anyBlocked = roles.some((r) => !grants.canAssign(r.id))
  const changed = !!picked && !currentIds.includes(pickedId)
  const name = firstName(user.fullName)
  const pendingLabel = t('userDetail.roleDialog.title', { name: user.fullName ?? '' })
  useEffect(() => {
    if (!changed) {
      return undefined
    }
    return registerPendingWork(pendingLabel)
  }, [changed, pendingLabel])

  const siteText = (both: boolean) => t(`userDetail.roleDialog.sites.${both ? 'both' : 'staff'}`)
  const scopeText = (value: string | undefined) => t(`userDetail.roleDialog.scopes.${value ?? 'none'}`)
  const beforeCount = current?.permissionCount ?? 0
  const afterCount = picked?.permissionCount ?? 0
  const delta = afterCount - beforeCount
  const beforeBoth = user.siteAccess === 'both'
  const afterBoth = picked?.audience !== 'staff'
  const rows: Array<{ key: string; field: string; before: string; after: string }> = []
  if (changed && picked) {
    rows.push({
      key: 'role',
      field: t('userDetail.roleDialog.diff.role'),
      before: (user.roles ?? []).map((r) => r.name).join(', ') || '—',
      after: picked.name ?? '',
    })
    if (delta !== 0) {
      rows.push({
        key: 'count',
        field: t('userDetail.roleDialog.diff.count'),
        before: t('userDetail.roleDialog.permissions', { count: beforeCount }),
        after: t(delta < 0 ? 'userDetail.roleDialog.lost' : 'userDetail.roleDialog.gained', {
          count: afterCount,
          delta: Math.abs(delta),
        }),
      })
    }
    if (beforeBoth !== afterBoth) {
      rows.push({
        key: 'site',
        field: t('userDetail.roleDialog.diff.site'),
        before: siteText(beforeBoth),
        after: siteText(afterBoth),
      })
    }
    if ((user.dataScope ?? 'none') !== (picked.dataScope ?? 'none')) {
      rows.push({
        key: 'scope',
        field: t('userDetail.roleDialog.diff.scope'),
        before: scopeText(user.dataScope),
        after: scopeText(picked.dataScope),
      })
    }
  }
  const losesAdminSite = changed && beforeBoth && !afterBoth
  const needsTwoFactor = changed && !!picked?.requiresTwoFactor && !user.twoFactorEnabled
  const heads = user.headOf ?? []

  const save = async () => {
    if (!picked) {
      return
    }
    setBusy(true)
    try {
      await putApiUsersIdRoles(user.id ?? '', { roleIds: [pickedId], version: sync.version })
      toast.show({
        tone: 'success',
        title: t('userDetail.roleDialog.done', { name: user.fullName ?? '', role: picked.name ?? '' }),
      })
      onClose()
      await onDone()
    } catch (e) {
      if (isStaleError(e)) {
        await onDone()
        return
      }
      const message = e instanceof ApiError ? errorText(e.code, e.message) : errorText('NETWORK')
      toast.show({
        tone: 'danger',
        title: t('common:feedback.saveFailed'),
        text: `${message} ${t('common:feedback.inputKept')}`,
        actionLabel: t('common:feedback.retry'),
        onAction: () => void save(),
      })
    } finally {
      setBusy(false)
    }
  }

  return (
    <Dialog
      open
      onOpenChange={(open) => {
        if (!open) {
          onClose()
        }
      }}
      size="md"
      icon={<IconShield />}
      iconTone="primary"
      title={t('userDetail.roleDialog.title', { name: user.fullName ?? '' })}
      description={t('userDetail.roleDialog.desc', { name })}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            {t('userDetail.roleDialog.cancel')}
          </Button>
          <Button
            variant="primary"
            loading={busy}
            disabled={!changed || !!sync.stale}
            onClick={() => void save()}
          >
            {changed && picked
              ? t('userDetail.roleDialog.submit', { role: picked.name ?? '' })
              : t('userDetail.roleDialog.submitIdle')}
          </Button>
        </>
      }
    >
      {sync.stale ? <StaleAlert stale={sync.stale} what="user" onLoad={sync.load} /> : null}
      <div className="ui-stack ui-stack--sm" role="radiogroup" aria-label={t('userDetail.roleDialog.group')}>
        {roles.map((role) => {
          const selected = role.id === pickedId
          const blocked = !grants.canAssign(role.id)
          return (
            <button
              key={role.id}
              type="button"
              className="ui-option ui-option--compact"
              role="radio"
              aria-checked={selected}
              aria-disabled={blocked || undefined}
              onClick={() => {
                if (!blocked) {
                  setPickedId(role.id ?? '')
                }
              }}
            >
              <span className={cn('ui-role__mark', `ui-tint-${role.tint ?? 1}`)}>{role.mark}</span>
              <span className="ui-option__text">
                <span className="ui-option__title">
                  {role.name}
                  {currentIds.includes(role.id ?? '') ? (
                    <>
                      {' '}
                      <Badge tone="outline" small>
                        {t('userDetail.roleDialog.current')}
                      </Badge>
                    </>
                  ) : null}
                </span>
                {blocked ? (
                  <Reason>{t('grants.roleBeyond')}</Reason>
                ) : (
                  <span className="ui-option__sub">
                    {t('userDetail.roleDialog.permissionsOf', {
                      count: role.permissionCount ?? 0,
                      total: role.permissionTotal ?? 0,
                    })}
                    {' · '}
                    {siteText(role.audience !== 'staff')}
                  </span>
                )}
              </span>
              <OptionMark pressed={selected} />
            </button>
          )
        })}
      </div>
      {anyBlocked ? <p className="ui-help">{t('grants.roleHelp')}</p> : null}
      {rows.length > 0 ? (
        <div className="ui-stack ui-stack--sm">
          <span className="ui-label">{t('userDetail.roleDialog.diff.title')}</span>
          <table className="ui-diff">
            <thead>
              <tr>
                <th scope="col">{t('userDetail.roleDialog.diff.item')}</th>
                <th scope="col">{t('userDetail.roleDialog.diff.before')}</th>
                <th scope="col">{t('userDetail.roleDialog.diff.after')}</th>
              </tr>
            </thead>
            <tbody>
              {rows.map((row) => (
                <tr key={row.key}>
                  <th scope="row">{row.field}</th>
                  <td className="ui-diff__old">{row.before}</td>
                  <td className="ui-diff__new">{row.after}</td>
                </tr>
              ))}
            </tbody>
          </table>
          <AppLink to="/admin/roles" className="ui-link">
            {t('userDetail.roleDialog.compare')}
          </AppLink>
        </div>
      ) : null}
      {losesAdminSite ? (
        <Alert tone="warning" title={t('userDetail.roleDialog.lossTitle', { name })}>
          {t('userDetail.roleDialog.lossText')}
          {heads.length > 0
            ? ` ${t('userDetail.roleDialog.lossHead', { name, department: heads.join(', ') })}`
            : ''}
        </Alert>
      ) : null}
      {needsTwoFactor ? (
        <Alert tone="warning" title={t('userDetail.roleDialog.twoFactorTitle', { name })}>
          {t('userDetail.roleDialog.twoFactorText', { role: picked?.name ?? '', name })}
        </Alert>
      ) : null}
    </Dialog>
  )
}
