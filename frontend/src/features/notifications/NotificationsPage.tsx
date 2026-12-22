import { useQueryClient } from '@tanstack/react-query'
import { useNavigate } from '@tanstack/react-router'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import {
  postApiNotificationsIdRead,
  postApiNotificationsReadAll,
  useGetApiNotifications,
} from '@/shared/api/generated/endpoints/notifications/notifications'
import type { NotificationDto } from '@/shared/api/generated/models'
import { formatRelative } from '@/shared/i18n'
import { Button, Segmented, Skeleton } from '@/shared/ui/controls'
import { EmptyState, Pager, PagerBar } from '@/shared/ui/feedback'
import { IconBell } from '@/shared/ui/icons'
import { Page, PageHead, Toolbar } from '@/shared/ui/layout'
import { NOTIFICATIONS_KEY } from './NotificationBell'
import { notificationIcon, notificationText } from './notificationView'

const PAGE_SIZE = 20
type Filter = 'all' | 'unread'

function isToday(value: string | undefined): boolean {
  if (!value) {
    return false
  }
  return new Date(value).toDateString() === new Date().toDateString()
}

/** Full list for both sites, grouped into today and earlier. The design has no board for this page, so it reuses the bell's rows. */
export function NotificationsPage() {
  const { t, i18n } = useTranslation('admin')
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const [page, setPage] = useState(1)
  const [filter, setFilter] = useState<Filter>('all')

  const query = useGetApiNotifications(
    { page, limit: PAGE_SIZE, unread: filter === 'unread' ? true : undefined },
    { query: { placeholderData: (prev) => prev, retry: false } },
  )
  const data = query.data?.data.data
  const items = data?.items ?? []
  const total = data?.total ?? 0
  const totalPages = Math.max(1, Math.ceil(total / PAGE_SIZE))

  const refresh = async () => {
    await queryClient.invalidateQueries({
      predicate: (q) => typeof q.queryKey[0] === 'string' && q.queryKey[0].startsWith(NOTIFICATIONS_KEY),
    })
  }

  const open = async (item: NotificationDto) => {
    if (!item.read && item.id) {
      try {
        await postApiNotificationsIdRead(item.id)
        await refresh()
      } catch {
        // Opening the target matters more than the read mark.
      }
    }
    if (item.path) {
      void navigate({ to: item.path as never })
    }
  }

  const markAll = async () => {
    await postApiNotificationsReadAll()
    await refresh()
  }

  const row = (item: NotificationDto) => (
    <a
      key={item.id}
      href="#"
      className={item.read ? 'ui-notif' : 'ui-notif is-unread'}
      onClick={(e) => {
        e.preventDefault()
        void open(item)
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
  )

  const today = items.filter((item) => isToday(item.createdAt))
  const earlier = items.filter((item) => !isToday(item.createdAt))

  return (
    <Page>
      <PageHead
        title={t('notifications.title')}
        desc={t('notifications.desc')}
        actions={
          <Button variant="secondary" onClick={() => void markAll()}>
            {t('notifications.markAll')}
          </Button>
        }
      />
      <Toolbar>
        <Segmented<Filter>
          mode="tabs"
          label={t('notifications.filter')}
          value={filter}
          onChange={(value) => {
            setFilter(value)
            setPage(1)
          }}
          items={[
            { value: 'all', label: t('notifications.all') },
            { value: 'unread', label: t('notifications.unread'), count: data?.unreadCount ?? 0 },
          ]}
        />
      </Toolbar>

      {query.isPending ? <Skeleton /> : null}
      {query.isError ? (
        <EmptyState
          icon={<IconBell />}
          tone="danger"
          title={t('notifications.loadFailed')}
          actions={
            <Button variant="secondary" onClick={() => void query.refetch()}>
              {t('notifications.retry')}
            </Button>
          }
        />
      ) : null}
      {!query.isPending && !query.isError && items.length === 0 ? (
        <EmptyState
          icon={<IconBell />}
          title={filter === 'unread' ? t('notifications.emptyUnread') : t('notifications.empty.title')}
          text={filter === 'unread' ? undefined : t('notifications.empty.text')}
        />
      ) : null}

      {today.length > 0 ? (
        <section>
          <h2 className="ui-section-title">{t('notifications.today')}</h2>
          <div className="ui-notif-list ui-notif-list--boxed">{today.map(row)}</div>
        </section>
      ) : null}
      {earlier.length > 0 ? (
        <section>
          <h2 className="ui-section-title">{t('notifications.earlier')}</h2>
          <div className="ui-notif-list ui-notif-list--boxed">{earlier.map(row)}</div>
        </section>
      ) : null}

      {total > PAGE_SIZE ? (
        <PagerBar summary={<span>{total}</span>}>
          <Pager
            page={page}
            totalPages={totalPages}
            onPage={setPage}
            labels={{
              nav: t('notifications.pager.nav'),
              prev: t('notifications.pager.prev'),
              next: t('notifications.pager.next'),
            }}
          />
        </PagerBar>
      ) : null}
    </Page>
  )
}
