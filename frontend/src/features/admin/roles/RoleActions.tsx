import { useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import { getApiRolesId, postApiRolesIdDefault } from '@/shared/api/generated/endpoints/roles/roles'
import type { RoleDetail, RoleListItem } from '@/shared/api/generated/models'
import { errorText } from '@/shared/i18n'
import { useToast } from '@/shared/ui/feedback'
import { RoleDeleteDialog } from './RoleDeleteDialog'
import { RoleFormDialog } from './RoleFormDialog'

type Dialog =
  | { kind: 'create'; name?: string }
  | { kind: 'edit'; role: RoleDetail }
  | { kind: 'clone'; id: string }
  | { kind: 'delete'; role: RoleListItem }

type Options = {
  roles: RoleListItem[]
  refresh: () => Promise<void>
  onSaved: (id: string, created: boolean) => void
  onDeleted: () => void
}

/** Dialog state and actions shared by the roles list and the role detail page. */
export function useRoleActions({ roles, refresh, onSaved, onDeleted }: Options): {
  create: (name?: string) => void
  edit: (id: string) => Promise<void>
  clone: (id: string) => void
  remove: (role: RoleListItem) => void
  makeDefault: (id: string) => Promise<void>
  dialogs: ReactNode
} {
  const { t } = useTranslation('admin')
  const toast = useToast()
  const [dialog, setDialog] = useState<Dialog | null>(null)
  const close = () => setDialog(null)

  const fail = (e: unknown) => {
    toast.show({
      tone: 'danger',
      title: e instanceof ApiError ? errorText(e.code, e.message) : errorText('NETWORK'),
    })
  }

  const edit = async (id: string) => {
    try {
      const response = await getApiRolesId(id)
      setDialog({ kind: 'edit', role: response.data.data as RoleDetail })
    } catch (e) {
      fail(e)
    }
  }

  const makeDefault = async (id: string) => {
    try {
      await postApiRolesIdDefault(id)
      toast.show({ tone: 'success', title: t('roles.defaultSet') })
      await refresh()
    } catch (e) {
      fail(e)
    }
  }

  const dialogs = (
    <>
      <RoleFormDialog
        open={dialog?.kind === 'create' || dialog?.kind === 'edit' || dialog?.kind === 'clone'}
        onClose={close}
        editing={dialog?.kind === 'edit' ? dialog.role : null}
        roles={roles}
        cloneFrom={dialog?.kind === 'clone' ? dialog.id : null}
        initialName={dialog?.kind === 'create' ? dialog.name : undefined}
        onSaved={(id) => onSaved(id, dialog?.kind !== 'edit')}
      />
      {dialog?.kind === 'delete' ? (
        <RoleDeleteDialog
          open
          onClose={close}
          role={dialog.role}
          roles={roles}
          onDone={() => {
            close()
            onDeleted()
          }}
        />
      ) : null}
    </>
  )

  return {
    create: (name) => setDialog({ kind: 'create', name }),
    edit,
    clone: (id) => setDialog({ kind: 'clone', id }),
    remove: (role) => setDialog({ kind: 'delete', role }),
    makeDefault,
    dialogs,
  }
}
