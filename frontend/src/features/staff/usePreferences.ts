import { useEffect } from 'react'
import i18n from '@/shared/i18n'
import { useAuth } from '@/shared/auth/authStore'
import { useTheme, type Density, type ThemeMode } from '@/shared/theme/ThemeProvider'

/** Applies the signed-in user's stored preferences once per login so they follow the account across devices. */
export function useApplyPreferences(): void {
  const { me } = useAuth()
  const { setMode, setDensity } = useTheme()
  const userId = me?.id
  const prefs = me?.preferences

  useEffect(() => {
    if (!userId || !prefs) {
      return
    }
    if (prefs.theme) setMode(prefs.theme as ThemeMode)
    if (prefs.density) setDensity(prefs.density as Density)
    if (prefs.language && !i18n.language.startsWith(prefs.language)) void i18n.changeLanguage(prefs.language)
    // Only when the account changes: later edits are applied by the settings page itself.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [userId])
}
