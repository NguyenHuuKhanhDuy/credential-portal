import type { TFunction } from 'i18next'
import { useTranslation } from 'react-i18next'
import { UserStatus, type UserListItem } from '@/shared/api/generated/models'
import { Button } from '@/shared/ui/controls'
import {
  IconEdit,
  IconLock,
  IconMail,
  IconMore,
  IconOpen,
  IconSend,
  IconShield,
  IconUnlock,
  IconUserX,
} from '@/shared/ui/icons'
import { Menu, MenuItem, MenuNote, MenuSeparator } from '@/shared/ui/overlays'
import { firstName } from './EditProfileDialog'

export type RowPermissions = {
  edit: boolean
  assign: boolean
  invite: boolean
  reset: boolean
  lock: boolean
}

export type RowActions = {
  onOpen: () => void
  onEdit: () => void
  onRole: () => void
  onSendReset: () => void
  onLock: () => void
  onUnlock: () => void
  onResend: () => void
  onRevoke: () => void
}

/** "3 days" or "5 hours" until the invitation stops working; nothing when it is already over. */
function expiresIn(expiresAt: string | null | undefined, t: TFunction<'admin'>): string | undefined {
  if (!expiresAt) {
    return undefined
  }
  const left = new Date(expiresAt).getTime() - Date.now()
  if (left <= 0) {
    return t('users.menu.expired')
  }
  const hours = Math.ceil(left / 3_600_000)
  const when =
    hours >= 24
      ? t('users.menu.days', { count: Math.ceil(hours / 24) })
      : t('users.menu.hours', { count: hours })
  return t('users.menu.expiresIn', { when })
}

/** False when the menu would hold only "open the detail page", which a click on the row already does. */
export function rowMenuHasActions(user: UserListItem, isSelf: boolean, can: RowPermissions): boolean {
  const pending = user.status === UserStatus.Pending
  const locked = user.status === UserStatus.Locked
  if (pending) {
    return can.invite || can.edit || can.assign
  }
  if (can.edit || can.assign) {
    return true
  }
  if (locked) {
    return can.lock && !isSelf
  }
  return can.reset || can.lock
}

/** The "…" menu of a row. It lists only what fits the state of the account; the dangerous action is always last. */
export function UserRowMenu({
  user,
  isSelf,
  can,
  actions,
}: {
  user: UserListItem
  isSelf: boolean
  can: RowPermissions
  actions: RowActions
}) {
  const { t } = useTranslation('admin')
  const name = user.fullName ?? ''
  const pending = user.status === UserStatus.Pending
  const locked = user.status === UserStatus.Locked
  const beyond = !isSelf && user.canManage === false
  const menuLabel = isSelf ? t('users.menu.labelSelf', { name }) : t('users.menu.label', { name })

  return (
    <Menu
      wide
      label={menuLabel}
      trigger={
        <Button variant="ghost" size="sm" icon aria-label={t('users.rowActions', { name })}>
          <IconMore />
        </Button>
      }
    >
      {pending ? (
        can.invite ? (
          <MenuItem
            icon={<IconSend />}
            blocked={beyond}
            hint={expiresIn(user.inviteExpiresAt, t)}
            onSelect={actions.onResend}
          >
            {t('users.menu.resend')}
          </MenuItem>
        ) : null
      ) : (
        <MenuItem icon={<IconOpen />} onSelect={actions.onOpen}>
          {t('users.menu.open')}
        </MenuItem>
      )}
      {locked && can.lock && !isSelf ? (
        <>
          <MenuItem icon={<IconUnlock />} blocked={beyond} onSelect={actions.onUnlock}>
            {t('users.menu.unlock')}
          </MenuItem>
          <MenuSeparator />
        </>
      ) : null}
      {can.edit ? (
        <MenuItem icon={<IconEdit />} onSelect={actions.onEdit}>
          {t('users.menu.edit')}
        </MenuItem>
      ) : null}
      {can.assign ? (
        <MenuItem icon={<IconShield />} disabled={isSelf} blocked={beyond} onSelect={actions.onRole}>
          {t('users.menu.changeRole')}
        </MenuItem>
      ) : null}
      {!pending && !locked && can.reset ? (
        <MenuItem icon={<IconMail />} disabled={isSelf} blocked={beyond} onSelect={actions.onSendReset}>
          {t('users.menu.sendReset')}
        </MenuItem>
      ) : null}
      {pending && can.invite ? (
        <>
          <MenuSeparator />
          <MenuItem danger blocked={beyond} icon={<IconUserX />} onSelect={actions.onRevoke}>
            {t('users.menu.revoke')}
          </MenuItem>
        </>
      ) : null}
      {!pending && !locked && can.lock ? (
        <>
          <MenuSeparator />
          <MenuItem danger icon={<IconLock />} disabled={isSelf} blocked={beyond} onSelect={actions.onLock}>
            {t('users.menu.lock')}
          </MenuItem>
        </>
      ) : null}
      {isSelf ? <MenuNote>{t('users.menu.selfNote')}</MenuNote> : null}
      {beyond ? (
        <MenuNote>
          {t('grants.menuNote', { first: firstName(name), role: user.roles?.[0]?.name ?? '' })}
        </MenuNote>
      ) : null}
    </Menu>
  )
}
