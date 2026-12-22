import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import { putApiUsersIdRoles } from '@/shared/api/generated/endpoints/users/users'
import { UserStatus, type RoleListItem, type UserListItem } from '@/shared/api/generated/models'
import { useAuth } from '@/shared/auth/authStore'
import { errorText } from '@/shared/i18n'
import { Avatar, Badge, Button, initialsOf, toneFor } from '@/shared/ui/controls'
import { Table, TableWrap, Th } from '@/shared/ui/data'
import { Alert } from '@/shared/ui/feedback'
import { IconShield } from '@/shared/ui/icons'
import { Dialog } from '@/shared/ui/overlays'
import { ListSelect } from '@/shared/ui/listbox'
import { useRoleOptions } from '../roleOptions'
import { firstAssignable, useGrants } from '../useGrants'
import { firstName } from './EditProfileDialog'

export type BulkSkipped = {
  id: string
  name: string
  reason: string
  resultReason?: string
  pending?: boolean
  /** Skipped because the person holds something the caller does not. */
  beyond?: boolean
}

export type BulkRoleResult = {
  changed: number
  roleName: string
  skipped: BulkSkipped[]
  /** People who now hold a role that requires two-factor and have not turned it on. */
  needTwoFactor: string[]
}

/** Gives the same new role to several people. Everyone is changed on its own, so one failure does not stop the rest. */
export function BulkRoleDialog({
  people,
  roles,
  onClose,
  onDone,
}: {
  people: UserListItem[] | null
  roles: RoleListItem[]
  onClose: () => void
  onDone: (result: BulkRoleResult) => Promise<void>
}) {
  return people ? (
    <BulkRoleForm
      key={people.map((p) => p.id).join(',')}
      people={people}
      roles={roles}
      onClose={onClose}
      onDone={onDone}
    />
  ) : null
}

function BulkRoleForm({
  people,
  roles,
  onClose,
  onDone,
}: {
  people: UserListItem[]
  roles: RoleListItem[]
  onClose: () => void
  onDone: (result: BulkRoleResult) => Promise<void>
}) {
  const { t } = useTranslation('admin')
  const { me } = useAuth()
  const grants = useGrants()
  const options = useRoleOptions(roles, grants.canAssign)
  const [chosen, setRoleId] = useState('')
  const roleId = chosen || firstAssignable(roles, grants.canAssign)
  const [busy, setBusy] = useState(false)
  const picked = roles.find((r) => r.id === roleId)

  const myself = people.filter((p) => p.id === me?.id)
  const beyond = people.filter((p) => p.id !== me?.id && p.canManage === false)
  // For a limited administrator, someone who already holds the role is left alone.
  const hasRole = (p: UserListItem) =>
    grants.restricted && (p.roles ?? []).length === 1 && p.roles?.[0]?.id === roleId
  const targets = people.filter((p) => p.id !== me?.id && p.canManage !== false && !hasRole(p))
  const unactivated = targets.filter((p) => p.status === UserStatus.Pending)
  const noTwoFactor = picked?.requiresTwoFactor
    ? targets.filter((p) => p.status !== UserStatus.Pending && !p.twoFactorEnabled)
    : []

  const save = async () => {
    if (!picked) {
      return
    }
    setBusy(true)
    let changed = 0
    const skipped: BulkSkipped[] = myself.map((p) => ({
      id: p.id ?? '',
      name: p.fullName ?? '',
      reason: t('users.bulkRole.selfReason'),
    }))
    skipped.push(
      ...beyond.map((p) => ({
        id: p.id ?? '',
        name: p.fullName ?? '',
        reason: errorText('PRIVILEGE_ESCALATION', t('grants.roleBeyond')),
      })),
    )
    for (const person of targets) {
      try {
        await putApiUsersIdRoles(person.id ?? '', { roleIds: [roleId] })
        changed += 1
      } catch (e) {
        skipped.push({
          id: person.id ?? '',
          name: person.fullName ?? '',
          reason: e instanceof ApiError ? errorText(e.code, e.message) : errorText('NETWORK'),
        })
      }
    }
    setBusy(false)
    const failed = new Set(skipped.map((s) => s.id))
    await onDone({
      changed,
      roleName: picked.name ?? '',
      skipped,
      needTwoFactor: noTwoFactor.filter((p) => !failed.has(p.id ?? '')).map((p) => p.fullName ?? ''),
    })
    onClose()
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
      title={t('users.bulkRole.title', { count: people.length })}
      description={t('users.bulkRole.desc')}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            {t('users.bulkRole.cancel')}
          </Button>
          <Button
            variant="primary"
            loading={busy}
            disabled={!picked || targets.length === 0}
            onClick={() => void save()}
          >
            {t('users.bulkRole.submit', { count: targets.length })}
          </Button>
        </>
      }
    >
      <div className="ui-field">
        <span className="ui-label" id="br-role-l">
          {t('users.bulkRole.role')}
          <span className="ui-label__req" aria-hidden="true">
            *
          </span>
        </span>
        <ListSelect labelledBy="br-role-l" value={roleId} options={options} onChange={setRoleId} />
        {options.some((o) => o.reason) ? <span className="ui-help">{t('grants.roleHelp')}</span> : null}
      </div>
      <TableWrap>
        <Table compact>
          <thead>
            <tr>
              <Th width={44}>{t('users.bulkRole.person')}</Th>
              <Th width={28}>{t('users.bulkRole.before')}</Th>
              <Th width={28}>{t('users.bulkRole.after')}</Th>
            </tr>
          </thead>
          <tbody>
            {people.map((person) => (
              <tr key={person.id}>
                <th scope="row">
                  <div className="ui-cell-user">
                    <Avatar
                      size="sm"
                      initials={initialsOf(person.fullName ?? '')}
                      tone={toneFor(person.id ?? '')}
                      pending={person.status === UserStatus.Pending}
                    />
                    <span>{person.fullName}</span>
                  </div>
                </th>
                <td>{(person.roles ?? []).map((r) => r.name).join(', ') || '—'}</td>
                <td>
                  {person.id === me?.id || person.canManage === false || hasRole(person) ? (
                    <span className="ui-muted">{t('users.bulkRole.unchanged')}</span>
                  ) : (
                    <Badge tone="primary">{picked?.name}</Badge>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </Table>
      </TableWrap>
      {myself.length > 0 ? <Alert tone="warning">{t('users.bulkRole.selfNote')}</Alert> : null}
      {noTwoFactor.length > 0 || unactivated.length > 0 ? (
        <Alert tone="info">
          {noTwoFactor.length > 0 ? (
            <>
              {t('users.bulkRole.twoFactorLead', { role: picked?.name ?? '' })}{' '}
              {noTwoFactor.map((p, i) => (
                <span key={p.id}>
                  {i > 0 ? ', ' : ''}
                  <strong>{p.fullName}</strong>
                </span>
              ))}{' '}
              {t('users.bulkRole.twoFactorTail')}{' '}
            </>
          ) : null}
          {unactivated.map((p, i) => (
            <span key={p.id}>
              {i > 0 ? ' ' : ''}
              <strong>{p.fullName}</strong>{' '}
              {t('users.bulkRole.pendingTail', { first: firstName(p.fullName) })}
            </span>
          ))}
        </Alert>
      ) : null}
    </Dialog>
  )
}
