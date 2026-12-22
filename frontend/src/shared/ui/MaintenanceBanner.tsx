import { useEffect, useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { AppLink } from '@/shared/lib/AppLink'
import { formatMaintenanceWindow, useSystemStatus } from '@/shared/lib/maintenance'
import { Button } from '@/shared/ui/controls'
import { IconWrench, IconX } from '@/shared/ui/icons'

const DISMISS_KEY = 'portal.maintenance.dismissed'
const LAST_HOUR_MS = 3_600_000

/** The banner markup from the design; the page decides when it is shown. */
export function MaintenanceBannerView({
  window,
  message,
  detail,
  onHide,
  hideLabel,
}: {
  window: string
  message?: string | null
  detail?: ReactNode
  onHide?: () => void
  hideLabel: string
}) {
  const { t } = useTranslation()
  return (
    <div className="ui-banner" role="status">
      <IconWrench />
      <span>
        <strong>{t('maintenanceBanner.title', { window })}</strong> {message}
      </span>
      {detail}
      <Button variant="ghost" icon size="sm" aria-label={hideLabel} onClick={onHide}>
        <IconX />
      </Button>
    </div>
  )
}

function readDismissed(): string | null {
  try {
    return sessionStorage.getItem(DISMISS_KEY)
  } catch {
    return null
  }
}

/** On top of every page from the start of the notice period. People can hide it, but it returns for the last hour. */
export function MaintenanceBanner({ detailTo }: { detailTo?: string }) {
  const { t, i18n } = useTranslation()
  const status = useSystemStatus()
  const [dismissed, setDismissed] = useState<string | null>(readDismissed)
  const [now, setNow] = useState(() => Date.now())

  useEffect(() => {
    const handle = setInterval(() => setNow(Date.now()), 60_000)
    return () => clearInterval(handle)
  }, [])

  const maintenance = status.data?.maintenance
  if (!maintenance?.startsAt || !maintenance.endsAt) {
    return null
  }

  const startsAt = new Date(maintenance.startsAt).getTime()
  const inLastHour = now >= startsAt - LAST_HOUR_MS
  if (dismissed === maintenance.startsAt && !inLastHour) {
    return null
  }

  const hide = () => {
    try {
      sessionStorage.setItem(DISMISS_KEY, maintenance.startsAt ?? '')
    } catch {
      // Storage can be blocked; the banner then simply hides until reload.
    }
    setDismissed(maintenance.startsAt ?? null)
  }

  return (
    <MaintenanceBannerView
      window={formatMaintenanceWindow(maintenance.startsAt, maintenance.endsAt, i18n.language)}
      message={maintenance.message}
      hideLabel={t('maintenanceBanner.hide')}
      onHide={hide}
      detail={
        detailTo ? (
          <AppLink className="ui-link ui-spacer" to={detailTo}>
            {t('maintenanceBanner.detail')}
          </AppLink>
        ) : (
          <span className="ui-spacer" />
        )
      }
    />
  )
}
