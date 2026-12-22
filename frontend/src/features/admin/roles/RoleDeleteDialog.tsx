import { useState } from 'react'
import { Trans, useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import { deleteApiRolesId, postApiRolesIdDefault } from '@/shared/api/generated/endpoints/roles/roles'
import type { RoleListItem } from '@/shared/api/generated/models'
import { errorText } from '@/shared/i18n'
import { cn } from '@/shared/lib/cn'
import { useGrants } from '../useGrants'
import { Button, Input, Select } from '@/shared/ui/controls'
import { Alert } from '@/shared/ui/feedback'
import { IconTrash, IconWarning } from '@/shared/ui/icons'
import { Dialog } from '@/shared/ui/overlays'

function RoleLead({ role, children }: { role: RoleListItem; children: React.ReactNode }) {
  return (
    <div className="ui-dialog__lead">
      <span className={cn('ui-role__mark', `ui-tint-${role.tint ?? 1}`)}>{role.mark}</span>
      <span>{children}</span>
    </div>
  )
}

/** Replacement roles never include the deleted role or an administrator role. */
function replacementOptions(role: RoleListItem, roles: RoleListItem[]): RoleListItem[] {
  return roles.filter((r) => r.id !== role.id && !(r.isSystem && r.audience === 'both'))
}

/** Delete flow: blocked for the default role, otherwise members must be moved to a replacement role and the name retyped. */
export function RoleDeleteDialog({ open, ...rest }: DeleteProps & { open: boolean }) {
  if (!open) {
    return null
  }

  return <RoleDelete {...rest} />
}

type DeleteProps = {
  onClose: () => void
  role: RoleListItem
  roles: RoleListItem[]
  onDone: () => void
}

function RoleDelete({ onClose, role, roles, onDone }: DeleteProps) {
  const { t } = useTranslation('admin')
  const members = role.memberCount ?? 0
  const grants = useGrants()
  const options = replacementOptions(role, roles).filter((r) => grants.canAssign(r.id))
  const [target, setTarget] = useState(() => options.find((r) => r.isDefault)?.id ?? options[0]?.id ?? '')
  const [typed, setTyped] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [picking, setPicking] = useState(false)
  const [newDefault, setNewDefault] = useState(() => options[0]?.id ?? '')

  const fail = (e: unknown) => {
    setError(e instanceof ApiError ? errorText(e.code, e.message) : errorText('NETWORK'))
  }

  const remove = async () => {
    setBusy(true)
    setError(null)
    try {
      await deleteApiRolesId(role.id ?? '', members > 0 ? { replacementRoleId: target } : undefined)
      onDone()
      onClose()
    } catch (e) {
      fail(e)
    } finally {
      setBusy(false)
    }
  }

  const changeDefault = async () => {
    setBusy(true)
    setError(null)
    try {
      await postApiRolesIdDefault(newDefault)
      onDone()
      onClose()
    } catch (e) {
      fail(e)
    } finally {
      setBusy(false)
    }
  }

  if (role.isDefault && picking) {
    return (
      <Dialog
        open
        onOpenChange={(next) => {
          if (!next) {
            onClose()
          }
        }}
        icon={<IconWarning />}
        iconTone="warning"
        title={t('roles.deleteConfirm.pickDefaultTitle')}
        footer={
          <>
            <Button variant="secondary" onClick={() => setPicking(false)}>
              {t('roles.deleteConfirm.cancel')}
            </Button>
            <Button
              variant="primary"
              loading={busy}
              disabled={!newDefault}
              onClick={() => void changeDefault()}
            >
              {t('roles.deleteConfirm.pickDefaultSubmit')}
            </Button>
          </>
        }
      >
        {error ? <Alert tone="danger">{error}</Alert> : null}
        <div className="ui-field">
          <label className="ui-label" htmlFor="role-new-default">
            {t('roles.deleteConfirm.pickDefaultLabel')}
          </label>
          <Select id="role-new-default" value={newDefault} onChange={(e) => setNewDefault(e.target.value)}>
            {options.map((r) => (
              <option key={r.id} value={r.id}>
                {r.name}
              </option>
            ))}
          </Select>
        </div>
      </Dialog>
    )
  }

  if (role.isDefault) {
    return (
      <Dialog
        open
        onOpenChange={(next) => {
          if (!next) {
            onClose()
          }
        }}
        icon={<IconWarning />}
        iconTone="warning"
        title={t('roles.deleteConfirm.defaultTitle', { name: role.name })}
        description={t('roles.deleteConfirm.defaultDesc')}
        footer={
          <>
            <Button variant="secondary" onClick={onClose}>
              {t('roles.deleteConfirm.close')}
            </Button>
            <Button variant="primary" onClick={() => setPicking(true)}>
              {t('roles.deleteConfirm.changeDefault')}
            </Button>
          </>
        }
      >
        <RoleLead role={role}>
          <Trans
            i18nKey="roles.deleteConfirm.members"
            ns="admin"
            values={{ count: members }}
            components={{ strong: <strong /> }}
          />
        </RoleLead>
      </Dialog>
    )
  }

  const confirmed = members === 0 || typed.trim() === (role.name ?? '')
  const ready = confirmed && (members === 0 || !!target)

  return (
    <Dialog
      open
      onOpenChange={(next) => {
        if (!next) {
          onClose()
        }
      }}
      icon={<IconTrash />}
      title={t('roles.deleteConfirm.title', { name: role.name })}
      description={t('roles.deleteConfirm.desc', { count: role.permissionCount ?? 0 })}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            {t('roles.deleteConfirm.cancel')}
          </Button>
          <Button variant="danger" loading={busy} disabled={!ready} onClick={() => void remove()}>
            {members > 0
              ? t('roles.deleteConfirm.confirmMove', { count: members })
              : t('roles.deleteConfirm.confirm')}
          </Button>
        </>
      }
    >
      {error ? <Alert tone="danger">{error}</Alert> : null}
      {members > 0 ? (
        <>
          <RoleLead role={role}>
            <Trans
              i18nKey="roles.deleteConfirm.members"
              ns="admin"
              values={{ count: members }}
              components={{ strong: <strong /> }}
            />
          </RoleLead>
          <div className="ui-field">
            <label className="ui-label" htmlFor="role-move-to">
              {t('roles.deleteConfirm.moveTo', { count: members })}
            </label>
            <Select id="role-move-to" value={target} onChange={(e) => setTarget(e.target.value)}>
              {options.map((r) => (
                <option key={r.id} value={r.id}>
                  {r.isDefault ? `${r.name} ${t('roles.deleteConfirm.defaultSuffix')}` : r.name}
                </option>
              ))}
            </Select>
            <span className="ui-help">{t('roles.deleteConfirm.moveHelp')}</span>
          </div>
          <div className="ui-field">
            <label className="ui-label" htmlFor="role-confirm">
              <Trans
                i18nKey="roles.deleteConfirm.typeToConfirm"
                ns="admin"
                values={{ name: role.name }}
                components={{ strong: <strong /> }}
              />
            </label>
            <Input
              id="role-confirm"
              autoComplete="off"
              value={typed}
              onChange={(e) => setTyped(e.target.value)}
            />
          </div>
        </>
      ) : null}
    </Dialog>
  )
}
