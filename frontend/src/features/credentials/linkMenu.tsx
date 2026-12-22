import { useNavigate } from '@tanstack/react-router'
import { useTranslation } from 'react-i18next'
import { useToast } from '@/shared/ui/feedback'
import {
  IconClock,
  IconCopy,
  IconOpen,
  IconRefresh,
  IconSend,
  IconTrash,
  IconUnlock,
  IconX,
} from '@/shared/ui/icons'
import { MenuItem, MenuSeparator } from '@/shared/ui/overlays'
import { linkApi } from './api'
import { copyText, errorText, isLive, type Kind } from './common'
import type { LinkAction } from './LinkDialogs'

export type MenuLink = {
  id?: string
  title?: string
  status?: string
  canManage?: boolean
  contentDeleted?: boolean
  authMode?: string
}

export function useCopyLink(kind: Kind) {
  const { t } = useTranslation('credentials')
  const toast = useToast()
  return async (id: string) => {
    try {
      const result = await linkApi[kind].address(id)
      await copyText(result.data.data?.url ?? '', toast, t, t('actions.linkCopied'))
    } catch (error) {
      toast.show({ tone: 'danger', title: t('actions.copyFailed'), text: errorText(error) })
    }
  }
}

/** Whether the menu of a link has anything to offer besides opening it. */
export function hasLinkActions(link: MenuLink): boolean {
  return !!link.canManage
}

/** The actions of one link, for the rows of a list and for the "…" of its page. */
export function LinkMenuItems({
  kind,
  link,
  inList,
  onAction,
}: {
  kind: Kind
  link: MenuLink
  inList?: boolean
  onAction: (action: LinkAction) => void
}) {
  const { t } = useTranslation('credentials')
  const navigate = useNavigate()
  const copyLink = useCopyLink(kind)
  const id = link.id ?? ''
  const status = link.status ?? ''
  const manage = !!link.canManage
  const act = (type: LinkAction['type']) => () => onAction({ type, id, title: link.title ?? '' })
  const open = inList ? (
    <MenuItem icon={<IconOpen />} onSelect={() => void navigate({ to: `/admin/credentials/${kind}/${id}` })}>
      {t('actions.open')}
    </MenuItem>
  ) : null

  if (!manage) {
    return open
  }

  const askAgain = (
    <MenuItem
      icon={<IconSend />}
      hint={kind === 'requests' ? t('actions.askAgainHint') : undefined}
      onSelect={() => void navigate({ to: `/admin/credentials/${kind}/new`, search: { from: id } as never })}
    >
      {kind === 'requests' ? t('actions.askAgain') : t('actions.sendAgain')}
    </MenuItem>
  )

  if (status === 'received') {
    return (
      <>
        {open}
        {askAgain}
        {link.contentDeleted ? null : (
          <>
            <MenuSeparator />
            <MenuItem danger icon={<IconTrash />} onSelect={act('purge')}>
              {t('actions.purge')}
            </MenuItem>
          </>
        )}
      </>
    )
  }

  if (!isLive(status)) {
    return (
      <>
        {open}
        {askAgain}
      </>
    )
  }

  return (
    <>
      {open}
      {status === 'locked' ? (
        <MenuItem icon={<IconUnlock />} onSelect={act('unlock')}>
          {t('actions.unlock')}
        </MenuItem>
      ) : (
        <>
          <MenuItem icon={<IconCopy />} onSelect={() => void copyLink(id)}>
            {t('actions.copyLink')}
          </MenuItem>
          <MenuItem icon={<IconClock />} onSelect={act('extend')}>
            {t('actions.extend')}
          </MenuItem>
        </>
      )}
      {link.authMode === 'Passcode' ? (
        <MenuItem icon={<IconRefresh />} onSelect={act('passcode')}>
          {t('detail.newPasscode')}
        </MenuItem>
      ) : null}
      <MenuSeparator />
      <MenuItem danger icon={<IconX />} onSelect={act('revoke')}>
        {kind === 'requests' ? t('actions.revoke') : t('actions.revokeNow')}
      </MenuItem>
    </>
  )
}
