import { putMePreferences } from '../api/generated/endpoints/me/me'
import type { PreferencesDto } from '../api/generated/models'
import { currentLanguage } from '../i18n'
import { getAuthState, reloadMe } from './authStore'

const DEFAULTS: Required<PreferencesDto> = {
  language: 'vi',
  theme: 'system',
  density: 'comfortable',
  timeZone: 'Asia/Ho_Chi_Minh',
  dateFormat: 'locale',
}

/**
 * Stores a preference on the signed-in account so it survives reloads and follows the user across devices.
 * Anonymous visitors (login page) keep it in localStorage only. Returns false when the save failed.
 */
export async function savePreferences(patch: Partial<PreferencesDto>): Promise<boolean> {
  const { status, me } = getAuthState()
  if (status !== 'authenticated' || !me) {
    return true
  }
  try {
    await putMePreferences({ ...DEFAULTS, language: currentLanguage(), ...me.preferences, ...patch })
    await reloadMe()
    return true
  } catch {
    return false
  }
}
