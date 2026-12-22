import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'

export type ThemeMode = 'light' | 'dark' | 'system'
export type Density = 'comfortable' | 'compact'

type ThemeContextValue = {
  mode: ThemeMode
  resolved: 'light' | 'dark'
  density: Density
  setMode: (mode: ThemeMode) => void
  setDensity: (density: Density) => void
  toggle: () => void
}

const ThemeContext = createContext<ThemeContextValue | null>(null)
const MODE_KEY = 'portal.theme'
const DENSITY_KEY = 'portal.density'

function readStored<T extends string>(key: string, allowed: readonly T[], fallback: T): T {
  try {
    const v = localStorage.getItem(key)
    return v && (allowed as readonly string[]).includes(v) ? (v as T) : fallback
  } catch {
    return fallback
  }
}

function systemPrefersDark() {
  return typeof window !== 'undefined' && window.matchMedia?.('(prefers-color-scheme: dark)').matches
}

/** The app root always has class "kt ui"; dark mode only adds class "dark" (per ui-kit.css). */
export function ThemeProvider({ children }: { children: ReactNode }) {
  const [mode, setModeState] = useState<ThemeMode>(() =>
    readStored(MODE_KEY, ['light', 'dark', 'system'], 'system'),
  )
  const [density, setDensityState] = useState<Density>(() =>
    readStored(DENSITY_KEY, ['comfortable', 'compact'], 'comfortable'),
  )
  const [systemDark, setSystemDark] = useState(systemPrefersDark)

  useEffect(() => {
    const mq = window.matchMedia?.('(prefers-color-scheme: dark)')
    if (!mq) return
    const onChange = (e: MediaQueryListEvent) => setSystemDark(e.matches)
    mq.addEventListener('change', onChange)
    return () => mq.removeEventListener('change', onChange)
  }, [])

  const resolved: 'light' | 'dark' = mode === 'system' ? (systemDark ? 'dark' : 'light') : mode

  useEffect(() => {
    const root = document.documentElement
    root.classList.add('kt', 'ui')
    root.classList.toggle('dark', resolved === 'dark')
    root.dataset.density = density
  }, [resolved, density])

  const setMode = useCallback((m: ThemeMode) => {
    setModeState(m)
    try {
      localStorage.setItem(MODE_KEY, m)
    } catch {
      /* storage unavailable: ignore */
    }
  }, [])
  const setDensity = useCallback((d: Density) => {
    setDensityState(d)
    try {
      localStorage.setItem(DENSITY_KEY, d)
    } catch {
      /* storage unavailable: ignore */
    }
  }, [])
  const toggle = useCallback(() => setMode(resolved === 'dark' ? 'light' : 'dark'), [resolved, setMode])

  const value = useMemo(
    () => ({ mode, resolved, density, setMode, setDensity, toggle }),
    [mode, resolved, density, setMode, setDensity, toggle],
  )
  return <ThemeContext.Provider value={value}>{children}</ThemeContext.Provider>
}

export function useTheme() {
  const ctx = useContext(ThemeContext)
  if (!ctx) throw new Error('useTheme phải nằm trong ThemeProvider')
  return ctx
}
