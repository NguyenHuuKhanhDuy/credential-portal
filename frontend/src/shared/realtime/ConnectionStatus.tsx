import { useTranslation } from 'react-i18next'
import { retryRealtime, useConnectionState } from './connection'

/** Shown beside the bell only while the live connection has been down for a while. */
export function ConnectionStatus() {
  const { t } = useTranslation('realtime')
  const { notice } = useConnectionState()

  if (notice === 'reconnecting') {
    return (
      <span className="ui-conn" role="status">
        <span className="ui-spinner" aria-hidden="true" />
        {t('conn.reconnecting')}
      </span>
    )
  }
  if (notice === 'offline') {
    return (
      <button type="button" className="ui-conn ui-conn--offline" onClick={retryRealtime}>
        {t('conn.offline')}
      </button>
    )
  }
  return null
}
