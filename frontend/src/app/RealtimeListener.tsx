import { useNavigate, useRouter } from '@tanstack/react-router'
import { useCallback, useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { NOTIFICATIONS_KEY } from '@/features/notifications/NotificationBell'
import { notificationText } from '@/features/notifications/notificationView'
import { downloadFile } from '@/shared/api/http'
import { markSessionRevoked } from '@/shared/api/session'
import type { MeResponse } from '@/shared/api/generated/models'
import {
  canUseAdminSite,
  clearSession,
  getAuthState,
  queryClient,
  reloadMe,
  useAuth,
} from '@/shared/auth/authStore'
import { formatDayTime } from '@/shared/i18n'
import { permissionTitle } from '@/shared/i18n/permissions'
import { onRealtime, startRealtime, stopRealtime, type RealtimeEvents } from '@/shared/realtime/connection'
import { Button } from '@/shared/ui/controls'
import { useToast } from '@/shared/ui/feedback'
import { IconAlert, IconLock } from '@/shared/ui/icons'
import { Dialog } from '@/shared/ui/overlays'

/** Reacts to the live events while someone is signed in. */
export function RealtimeListener() {
  const { status } = useAuth()
  // Mounted only while signed in, so its dialogs never outlive the session they belong to.
  return status === 'authenticated' ? <Listener /> : null
}

type Toast = Parameters<ReturnType<typeof useToast>['show']>[0]

type LostAccess = {
  by: string | null
  at: string
  page: string
  from: string
  to: string
  lost: string[]
}

/** Toasts raised within this window are merged into one. */
const BATCH_MS = 800

function clock(at: string): string {
  return new Intl.DateTimeFormat('vi-VN', { hour: '2-digit', minute: '2-digit', hour12: false }).format(
    new Date(at),
  )
}

function fileSize(bytes: number, language: string): string {
  const unit = bytes >= 1024 * 1024 ? 'MB' : 'KB'
  const value = bytes / (unit === 'MB' ? 1024 * 1024 : 1024)
  return `${new Intl.NumberFormat(language, { maximumFractionDigits: 1 }).format(value)} ${unit}`
}

function access(me: MeResponse): string {
  return JSON.stringify([[...(me.permissions ?? [])].sort(), me.scopes, [...(me.roles ?? [])].sort()])
}

function refreshNotifications() {
  void queryClient.invalidateQueries({
    predicate: (q) => typeof q.queryKey[0] === 'string' && q.queryKey[0].startsWith(NOTIFICATIONS_KEY),
  })
}

function Listener() {
  const { t, i18n } = useTranslation(['realtime', 'admin', 'common'])
  const toast = useToast()
  const navigate = useNavigate()
  const router = useRouter()
  const [revoked, setRevoked] = useState<RealtimeEvents['session.revoked'] | null>(null)
  const [lostAccess, setLostAccess] = useState<LostAccess | null>(null)
  const batch = useRef<Toast[]>([])
  const batchTimer = useRef<number | undefined>(undefined)

  const queueToast = useCallback(
    (item: Toast) => {
      batch.current.push(item)
      if (batch.current.length > 1) {
        return
      }
      batchTimer.current = window.setTimeout(() => {
        const items = batch.current
        batch.current = []
        if (items.length === 1) {
          toast.show(items[0]!)
          return
        }
        const staff = !window.location.pathname.startsWith('/admin')
        toast.show({
          tone: 'info',
          title: t('toast.batch', { count: items.length }),
          actionLabel: t('toast.open'),
          onAction: () => void navigate({ to: staff ? '/notifications' : '/admin/notifications' }),
        })
      }, BATCH_MS)
    },
    [navigate, t, toast],
  )

  const syncAccess = useCallback(
    async (by: string | null, at: string, announce: boolean) => {
      const before = getAuthState().me
      await reloadMe()
      const after = getAuthState().me
      void queryClient.invalidateQueries()
      if (!before || !after || access(before) === access(after)) {
        return
      }
      const page = router.state.matches.at(-1)?.staticData
      const held = new Set(after.permissions ?? [])
      if (page?.permission && !held.has(page.permission)) {
        setLostAccess({
          by,
          at,
          page: page.titleKey ? t(page.titleKey, { ns: 'common' }) : '',
          from: (before.roles ?? []).join(', '),
          to: (after.roles ?? []).join(', '),
          lost: (before.permissions ?? []).filter((code) => !held.has(code)),
        })
      } else if (announce) {
        toast.show({ tone: 'info', title: t('perms.title'), text: t('perms.toastText') })
      }
    },
    [router, t, toast],
  )

  useEffect(() => {
    startRealtime()
    return () => {
      window.clearTimeout(batchTimer.current)
      batch.current = []
      stopRealtime()
    }
  }, [])

  useEffect(() => {
    const offs = [
      onRealtime('session.revoked', (event) => {
        // The token goes at once; the page stays behind the dialog until the person leaves it.
        markSessionRevoked()
        stopRealtime()
        setRevoked(event)
      }),
      onRealtime('permissions.changed', (event) => void syncAccess(event.by, event.at, true)),
      onRealtime('reconnected', () => {
        refreshNotifications()
        void syncAccess(null, new Date().toISOString(), false)
      }),
      onRealtime('notification.new', (event) => {
        refreshNotifications()
        if (!event.actionRequired) {
          return
        }
        const path = event.path
        queueToast({
          tone: 'info',
          title: notificationText(event, t, i18n.language),
          actionLabel: path ? t('toast.view') : undefined,
          onAction: path ? () => void navigate({ to: path as never }) : undefined,
        })
      }),
      onRealtime('export.ready', (event) => {
        queueToast({
          tone: 'success',
          title: t('toast.exportTitle'),
          text: t('toast.exportText', {
            name: event.fileName,
            size: fileSize(event.size, i18n.language),
            hours: event.hours,
          }),
          actionLabel: t('toast.download'),
          onAction: () => {
            void downloadFile(`/api/exports/${event.id}`, event.fileName).catch(() => {
              void navigate({ to: `/admin/exports/${event.id}` as never })
            })
          },
        })
      }),
    ]
    return () => offs.forEach((off) => off())
  }, [i18n.language, navigate, queueToast, syncAccess, t])

  const toLogin = () => {
    clearSession()
    void navigate({ to: '/login' })
  }

  const toHome = () => {
    const me = getAuthState().me
    setLostAccess(null)
    void navigate({ to: canUseAdminSite(me) ? '/admin/dashboard' : '/settings' })
  }

  const locked = revoked?.reason === 'user_locked'
  const reason =
    revoked &&
    (['revoked_by_admin', 'revoked_by_user', 'credentials_reset', 'password_reset'].includes(revoked.reason)
      ? revoked.reason
      : locked
        ? revoked.by
          ? 'user_locked'
          : 'user_locked_auto'
        : 'other')

  return (
    <>
      <Dialog
        open={!!revoked}
        onOpenChange={() => {
          /* cannot be dismissed: the session is over */
        }}
        role="alertdialog"
        icon={<IconLock />}
        iconTone="danger"
        title={t(locked ? 'revoked.lockedTitle' : 'revoked.signedOutTitle')}
        description={
          revoked
            ? t(`revoked.${reason}`, {
                by: revoked.by ?? t('revoked.someone'),
                time: clock(revoked.at),
              })
            : undefined
        }
        footer={
          <Button variant="primary" onClick={toLogin}>
            {t('revoked.login')}
          </Button>
        }
      />
      <Dialog
        open={!!lostAccess && !revoked}
        onOpenChange={() => {
          /* the only way out is the button */
        }}
        role="alertdialog"
        icon={<IconAlert />}
        iconTone="warning"
        title={t('perms.title')}
        description={
          lostAccess
            ? [
                lostAccess.from !== lostAccess.to
                  ? t('perms.rolesChanged', {
                      by: lostAccess.by ?? t('revoked.someone'),
                      from: lostAccess.from,
                      to: lostAccess.to,
                      time: formatDayTime(lostAccess.at),
                    })
                  : t('perms.permsChanged', {
                      by: lostAccess.by ?? t('revoked.someone'),
                      time: formatDayTime(lostAccess.at),
                    }),
                t('perms.lostPage', { page: lostAccess.page }),
              ].join(' ')
            : undefined
        }
        footer={
          <Button variant="primary" onClick={toHome}>
            {t('perms.home')}
          </Button>
        }
      >
        {lostAccess && lostAccess.lost.length > 0 ? (
          <div className="ui-field">
            <span className="ui-label">{t('perms.lostLabel')}</span>
            <ul className="ui-dialog__changes">
              {lostAccess.lost.map((code) => (
                <li key={code}>{permissionTitle(code)}</li>
              ))}
            </ul>
          </div>
        ) : null}
      </Dialog>
    </>
  )
}
