import { useTranslation } from 'react-i18next'
import type { RoleListItem } from '@/shared/api/generated/models'
import type { ListOption } from '@/shared/ui/listbox'

/** Role choices for a listbox; the ones the caller cannot give stay listed, with the reason. */
export function useRoleOptions(roles: RoleListItem[], canAssign: (roleId: string) => boolean): ListOption[] {
  const { t } = useTranslation('admin')
  return roles.map((role) => {
    const count = t('userDetail.roleDialog.permissionsOf', {
      count: role.permissionCount ?? 0,
      total: role.permissionTotal ?? 0,
    })
    const site = t(`userDetail.roleDialog.sites.${role.audience !== 'staff' ? 'both' : 'staff'}`)
    return {
      value: role.id ?? '',
      title: role.name ?? '',
      sub: `${count} · ${site}`,
      reason: canAssign(role.id ?? '') ? undefined : t('grants.roleBeyond'),
    }
  })
}
