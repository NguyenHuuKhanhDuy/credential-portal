import { useNavigate } from '@tanstack/react-router'
import { useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { postAuthLogout } from '@/shared/api/generated/endpoints/auth/auth'
import { emitSessionEvent, setAccessToken } from '@/shared/api/session'
import { signOut, useAuth } from '@/shared/auth/authStore'
import { usePendingWork } from '@/shared/lib/pendingWork'
import { Button } from '@/shared/ui/controls'
import { Alert } from '@/shared/ui/feedback'
import { IconClock } from '@/shared/ui/icons'
import { Dialog } from '@/shared/ui/overlays'

/** Every tab writes here, so activity in one tab keeps all of them signed in. */
export const ACTIVITY_KEY = 'portal:last-activity'
const WARN_MS = 60_000
const THROTTLE_MS = 1000
const EVENTS = ['pointerdown', 'pointermove', 'keydown', 'wheel', 'touchstart'] as const

function readActivity(): number {
  const value = Number(window.localStorage.getItem(ACTIVITY_KEY))
  return Number.isFinite(value) && value > 0 ? value : Date.now()
}

function writeActivity(): void {
  window.localStorage.setItem(ACTIVITY_KEY, String(Date.now()))
}

function clock(ms: number): string {
  const total = Math.max(0, Math.ceil(ms / 1000))
  const minutes = String(Math.floor(total / 60)).padStart(2, '0')
  const seconds = String(total % 60).padStart(2, '0')
  return `${minutes}:${seconds}`
}

/** Mounted only while signed in: signing out discards the timers. */
export function IdleWarning() {
  const { status } = useAuth()
  return status === 'authenticated' ? <IdleWatcher /> : null
}

function IdleWatcher() {
  const { t } = useTranslation('errors')
  const { me } = useAuth()
  const navigate = useNavigate()
  const work = usePendingWork()
  const idleMs = (me?.idleSignOutMinutes ?? 120) * 60_000
  const [left, setLeft] = useState<number | null>(null)
  const warning = useRef(false)
  const lastWrite = useRef(0)

  useEffect(() => {
    writeActivity()
    let lastX = -1
    let lastY = -1
    const onActivity = (event: Event) => {
      // The browser repeats a mouse move when the page changes under a still pointer; only real movement counts.
      if (event instanceof PointerEvent && event.type === 'pointermove') {
        const moved = Math.abs(event.clientX - lastX) + Math.abs(event.clientY - lastY)
        lastX = event.clientX
        lastY = event.clientY
        if (moved < 4) {
          return
        }
      }
      const now = Date.now()
      if (warning.current || now - lastWrite.current < THROTTLE_MS) {
        return
      }
      lastWrite.current = now
      writeActivity()
    }
    for (const name of EVENTS) {
      window.addEventListener(name, onActivity, { passive: true, capture: true })
    }
    const timer = window.setInterval(() => {
      const remaining = readActivity() + idleMs - Date.now()
      if (remaining <= 0) {
        window.clearInterval(timer)
        warning.current = false
        setLeft(null)
        void postAuthLogout()
          .catch(() => undefined)
          .finally(() => {
            setAccessToken(null)
            emitSessionEvent('session-expired')
          })
      } else if (remaining <= WARN_MS) {
        warning.current = true
        setLeft(remaining)
      } else {
        warning.current = false
        setLeft(null)
      }
    }, 500)
    return () => {
      window.clearInterval(timer)
      for (const name of EVENTS) {
        window.removeEventListener(name, onActivity, { capture: true })
      }
    }
  }, [idleMs])

  const minutes = idleMs / 60_000
  const format = (value: number) => {
    const hours = Math.floor(value / 60)
    const rest = value % 60
    if (hours === 0) {
      return t('idle.minutes', { count: rest })
    }
    return rest === 0 ? t('idle.hours', { count: hours }) : t('idle.hoursMinutes', { hours, minutes: rest })
  }

  const keepWorking = () => {
    warning.current = false
    lastWrite.current = Date.now()
    writeActivity()
    setLeft(null)
  }

  const leave = async () => {
    warning.current = false
    setLeft(null)
    await signOut()
    void navigate({ to: '/login' })
  }

  return (
    <Dialog
      open={left !== null}
      onOpenChange={() => {
        /* only the two buttons close it */
      }}
      size="md"
      icon={<IconClock />}
      iconTone="warning"
      title={
        <>
          {t('idle.title')} <span className="ui-mono">{clock(left ?? 0)}</span>
        </>
      }
      description={t('idle.desc', { idle: format(Math.max(1, minutes - 1)), total: format(minutes) })}
      footer={
        <>
          <Button variant="ghost" onClick={() => void leave()}>
            {t('idle.signOut')}
          </Button>
          <span className="ui-spacer" />
          <Button variant="primary" onClick={keepWorking}>
            {t('idle.keep')}
          </Button>
        </>
      }
    >
      {work.length > 0 ? (
        <Alert tone="warning">
          {t('idle.workBefore')} <strong>{work.join(', ')}</strong>. {t('idle.workAfter')}
        </Alert>
      ) : null}
    </Dialog>
  )
}
