import { useQueryClient } from '@tanstack/react-query'
import { useNavigate } from '@tanstack/react-router'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import {
  useGetApiNotifications,
  postApiNotificationsIdRead,
  postApiNotificationsReadAll,
} from '@/shared/api/generated/endpoints/notifications/notifications'
import type { NotificationDto } from '@/shared/api/generated/models'
import { formatRelative } from '@/shared/i18n'
import { useConnectionState } from '@/shared/realtime/connection'
import { ConnectionStatus } from '@/shared/realtime/ConnectionStatus'
import { AppLink } from '@/shared/lib/AppLink'
import { Button, Segmented } from '@/shared/ui/controls'
import { IconBell } from '@/shared/ui/icons'
import { Popover } from '@/shared/ui/overlays'
import { notificationIcon, notificationText } from './notificationView'

type Filter = 'all' | 'unread'

export const NOTIFICATIONS_KEY = '/api/notifications'

/** Bell in the top bar: the 5 latest notifications, with read state. Updated live; polls only while the live connection is down. */
export function NotificationBell({ allTo }: { allTo: string }) {
  const { t, i18n } = useTranslation('admin')
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const [open, setOpen] = useState(false)
  const [filter, setFilter] = useState<Filter>('all')

  const { connected } = useConnectionState()

  const query = useGetApiNotifications(
    { page: 1, limit: 5, unread: filter === 'unread' ? true : undefined },
    { query: { refetchInterval: connected ? false : 60_000, refetchOnWindowFocus: true, retry: false } },
  )
  const items = query.data?.data.data?.items ?? []
  const unread = query.data?.data.data?.unreadCount ?? 0

  const refresh = async () => {
    await queryClient.invalidateQueries({
      predicate: (q) => typeof q.queryKey[0] === 'string' && q.queryKey[0].startsWith(NOTIFICATIONS_KEY),
    })
  }

  const openItem = async (item: NotificationDto) => {
    setOpen(false)
    if (!item.read && item.id) {
      try {
        await postApiNotificationsIdRead(item.id)
        await refresh()
      } catch {
        // Reading state is a convenience; the target should still open.
      }
    }
    if (item.path) {
      void navigate({ to: item.path as never })
    }
  }

  const markAll = async () => {
    try {
      await postApiNotificationsReadAll()
      await refresh()
    } catch {
      // The list stays as it was and the button can be pressed again.
    }
  }

  return (
    <>
      <ConnectionStatus />
      <Popover
        open={open}
        onOpenChange={setOpen}
        align="end"
        className="ui-popover"
        trigger={
          <Button
            variant="soft"
            icon
            className="ui-btn--notify"
            aria-label={unread > 0 ? t('notifications.bellNew', { count: unread }) : t('notifications.bell')}
          >
            <IconBell />
            {unread > 0 ? <span className="ui-dot" /> : null}
          </Button>
        }
      >
        <div role="dialog" aria-label={t('notifications.title')}>
          <div className="ui-popover__head">
            <h2 className="ui-popover__title">{t('notifications.title')}</h2>
            <Segmented<Filter>
              mode="tabs"
              size="sm"
              className="ui-spacer"
              label={t('notifications.filter')}
              value={filter}
              onChange={setFilter}
              items={[
                { value: 'all', label: t('notifications.all') },
                { value: 'unread', label: t('notifications.unread'), count: unread },
              ]}
            />
          </div>
          <div className="ui-notif-list">
            {items.length === 0 ? (
              <p className="ui-cmdk__empty">
                {filter === 'unread' ? t('notifications.emptyUnread') : t('notifications.empty.title')}
              </p>
            ) : null}
            {items.map((item) => (
              <a
                key={item.id}
                href="#"
                className={item.read ? 'ui-notif' : 'ui-notif is-unread'}
                onClick={(e) => {
                  e.preventDefault()
                  void openItem(item)
                }}
              >
                <span className="ui-notif__icon" aria-hidden="true">
                  {notificationIcon(item.type ?? '')}
                </span>
                <span className="ui-notif__body">
                  <span className="ui-notif__text">{notificationText(item, t, i18n.language)}</span>
                  <span className="ui-notif__time">{formatRelative(item.createdAt)}</span>
                </span>
                {item.read ? null : <span className="ui-sr-only">{t('notifications.unreadLabel')}</span>}
              </a>
            ))}
          </div>
          <div className="ui-popover__foot ui-toolbar">
            <Button variant="ghost" size="sm" onClick={() => void markAll()}>
              {t('notifications.markAll')}
            </Button>
            <AppLink to={allTo} className="ui-link ui-spacer" onClick={() => setOpen(false)}>
              {t('notifications.seeAll')}
            </AppLink>
          </div>
        </div>
      </Popover>
    </>
  )
}
