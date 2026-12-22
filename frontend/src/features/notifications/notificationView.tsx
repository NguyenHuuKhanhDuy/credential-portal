import type { TFunction } from 'i18next'
import type { ReactNode } from 'react'
import type { NotificationDto } from '@/shared/api/generated/models'
import { formatMaintenanceWindow } from '@/shared/lib/maintenance'
import {
  IconBell,
  IconDownload,
  IconKey,
  IconLock,
  IconMail,
  IconMonitor,
  IconShield,
  IconSliders,
  IconUserPlus,
  IconWrench,
} from '@/shared/ui/icons'

const ICONS: Record<string, ReactNode> = {
  role_permissions_changed: <IconShield />,
  user_locked: <IconLock />,
  invite_accepted: <IconUserPlus />,
  settings_changed: <IconSliders />,
  maintenance: <IconWrench />,
  new_device_login: <IconMonitor />,
  email_test: <IconMail />,
  export_ready: <IconDownload />,
  credential_opened: <IconKey />,
  credential_submitted: <IconKey />,
  credential_viewed: <IconKey />,
  credential_used_up: <IconKey />,
  credential_locked: <IconLock />,
}

export function notificationIcon(type: string): ReactNode {
  return ICONS[type] ?? <IconBell />
}

/** Renders the sentence from the type and arguments, in the reader's language. */
export function notificationText(
  item: Pick<NotificationDto, 'type' | 'args'>,
  t: TFunction,
  language: string,
): string {
  const args: Record<string, string> = { ...(item.args ?? {}) }
  if (item.type === 'maintenance' && args.startsAt && args.endsAt) {
    args.window = formatMaintenanceWindow(args.startsAt, args.endsAt, language)
  }
  if (item.type === 'settings_changed' && args.group) {
    args.group = t(`notifications.groups.${args.group}`, { defaultValue: args.group })
  }
  if (item.type === 'export_ready' && args.kind) {
    args.kind = t(`users.exportDialog.kind.${args.kind}`, { defaultValue: args.kind })
  }
  const key = item.type === 'user_locked' && args.attempts ? 'user_locked_auto' : (item.type ?? '')
  return t(`notifications.types.${key}`, { ...args, defaultValue: item.type ?? '' })
}
