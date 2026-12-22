import { useGetApiUsersIdDetail } from '@/shared/api/generated/endpoints/users/users'
import type { RoleListItem } from '@/shared/api/generated/models'
import { ChangeRoleDialog } from './ChangeRoleDialog'
import { EditProfileDialog } from './EditProfileDialog'

/** The edit and role dialogs take the full detail of a person, so a row loads it when its menu item is chosen. */
export function RowEditDialog({
  id,
  onClose,
  onDone,
}: {
  id: string | null
  onClose: () => void
  onDone: () => Promise<void>
}) {
  const detail = useGetApiUsersIdDetail(id ?? '', { query: { enabled: !!id } })
  return (
    <EditProfileDialog
      user={id ? (detail.data?.data.data ?? null) : null}
      onClose={onClose}
      onDone={onDone}
    />
  )
}

export function RowRoleDialog({
  id,
  roles,
  onClose,
  onDone,
}: {
  id: string | null
  roles: RoleListItem[]
  onClose: () => void
  onDone: () => Promise<void>
}) {
  const detail = useGetApiUsersIdDetail(id ?? '', { query: { enabled: !!id } })
  return (
    <ChangeRoleDialog
      user={id ? (detail.data?.data.data ?? null) : null}
      roles={roles}
      onClose={onClose}
      onDone={onDone}
    />
  )
}
