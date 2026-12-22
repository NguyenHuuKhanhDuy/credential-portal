import { useSyncExternalStore } from 'react'
import { QueryClient } from '@tanstack/react-query'
import { getMe } from '../api/generated/endpoints/me/me'
import { postAuthLogout } from '../api/generated/endpoints/auth/auth'
import type { MeResponse } from '../api/generated/models'
import { refreshOnce } from '../api/http'
import { setAccessToken } from '../api/session'
import i18n from '../i18n'

export type AuthStatus = 'loading' | 'anonymous' | 'authenticated'
export type AuthState = { status: AuthStatus; me: MeResponse | null }

export const queryClient = new QueryClient({
  defaultOptions: { queries: { retry: false, refetchOnWindowFocus: false, staleTime: 30_000 } },
})

// The API localizes its answers by Accept-Language, so a language switch makes every cached answer stale.
// Active screens refetch at once; the rest refetch the next time they are opened. No page reload needed.
i18n.on('languageChanged', () => {
  void queryClient.invalidateQueries()
})

let state: AuthState = { status: 'loading', me: null }
const listeners = new Set<() => void>()

function setState(next: AuthState): void {
  state = next
  listeners.forEach((listener) => listener())
}

export function getAuthState(): AuthState {
  return state
}

export function subscribeAuth(listener: () => void): () => void {
  listeners.add(listener)
  return () => {
    listeners.delete(listener)
  }
}

export function useAuth(): AuthState {
  return useSyncExternalStore(subscribeAuth, getAuthState, getAuthState)
}

async function loadMe(): Promise<boolean> {
  try {
    const result = await getMe()
    const me = result.data.data
    if (!me) {
      return false
    }
    setState({ status: 'authenticated', me })
    return true
  } catch {
    return false
  }
}

/** Restores the session on page load: refresh cookie -> access token -> /me. */
export async function restoreSession(): Promise<void> {
  const refreshed = await refreshOnce()
  if (!refreshed || !(await loadMe())) {
    setAccessToken(null)
    setState({ status: 'anonymous', me: null })
  }
}

/** Call after /auth/login or /auth/2fa returned an access token. */
export async function startSession(accessToken: string): Promise<boolean> {
  setAccessToken(accessToken)
  const loaded = await loadMe()
  if (!loaded) {
    setAccessToken(null)
    setState({ status: 'anonymous', me: null })
  }
  return loaded
}

/** Re-reads /me (after the user changes profile, preferences or 2FA). */
export async function reloadMe(): Promise<void> {
  await loadMe()
}

/** Drops the local session without calling the API (refresh already failed). */
export function clearSession(): void {
  setAccessToken(null)
  queryClient.clear()
  setState({ status: 'anonymous', me: null })
}

/** Revokes the refresh token on the server first, then clears the in-memory token. */
export async function signOut(): Promise<void> {
  try {
    await postAuthLogout()
  } catch {
    /* the local session is cleared even when the server cannot be reached */
  }
  clearSession()
}

export function hasPermission(me: MeResponse | null, code: string): boolean {
  return !!me?.permissions?.includes(code)
}

export function canUseAdminSite(me: MeResponse | null): boolean {
  return !!me?.permissions?.some(
    (code) => code.startsWith('users.') || code.startsWith('roles.') || code.startsWith('audit.'),
  )
}
