import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import { useSystemStatus } from './maintenance'

const STORAGE_KEY = 'portal.brand'

type StoredBrand = { name: string; logo: string | null }

function readStored(): StoredBrand | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY)
    if (!raw) {
      return null
    }
    const value = JSON.parse(raw) as Partial<StoredBrand>
    return typeof value.name === 'string' && value.name
      ? { name: value.name, logo: value.logo ?? null }
      : null
  } catch {
    return null
  }
}

function writeStored(value: StoredBrand | null): void {
  try {
    if (value) {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(value))
    } else {
      localStorage.removeItem(STORAGE_KEY)
    }
  } catch {
    /* storage can be full or blocked; the brand then just loads from the API each time */
  }
}

/**
 * Company name, one-letter mark and logo. The last known brand (kept in localStorage) is shown at once, then replaced
 * by the answer from the API. The placeholder name appears only when nothing is stored and the company has no name.
 */
export function useBrand() {
  const { t } = useTranslation()
  const { data, isPending } = useSystemStatus()
  const fetchedName = data?.company?.name?.trim() ?? ''
  const fetchedLogo = data?.company?.logo || null

  useEffect(() => {
    if (!data) {
      return
    }
    writeStored(fetchedName ? { name: fetchedName, logo: fetchedLogo } : null)
  }, [data, fetchedName, fetchedLogo])

  const stored = isPending ? readStored() : null
  const name = fetchedName || stored?.name || ''
  const logo = fetchedName ? fetchedLogo : (stored?.logo ?? null)
  if (name) {
    return { name, mark: (Array.from(name)[0] ?? 'N').toUpperCase(), logo }
  }

  return { name: isPending ? '' : t('brand.name'), mark: 'N', logo: null }
}
