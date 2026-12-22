import { ApiError, parseEnvelope } from './errors'
import { emitSessionEvent, getAccessToken, setAccessToken } from './session'

const CSRF_HEADER = { 'X-Requested-With': 'portal-web' }
const AUTH_PATHS = [
  '/auth/login',
  '/auth/2fa',
  '/auth/refresh',
  '/auth/logout',
  '/auth/forgot-password',
  '/auth/reset-password',
  '/auth/invitation',
  '/auth/accept-invite',
  // Partners have no account: a 401 here is about the link, never a reason to refresh a session.
  '/api/public/',
]

let refreshInFlight: Promise<boolean> | null = null

function currentLanguage(): string {
  return document.documentElement.lang || 'vi'
}

/**
 * Calls /auth/refresh at most once at a time: concurrent callers share the same promise,
 * so five parallel 401s cause a single refresh (the refresh token rotates on every call).
 */
export function refreshOnce(): Promise<boolean> {
  if (refreshInFlight) {
    return refreshInFlight
  }

  refreshInFlight = (async () => {
    try {
      const response = await fetch('/auth/refresh', {
        method: 'POST',
        credentials: 'include',
        headers: { ...CSRF_HEADER, 'Accept-Language': currentLanguage() },
      })
      const text = await response.text()
      const { body, error } = parseEnvelope(response.status, text)
      if (error || !body?.data) {
        return false
      }
      const token = (body.data as { accessToken?: string }).accessToken
      if (!token) {
        return false
      }
      setAccessToken(token)
      return true
    } catch {
      return false
    } finally {
      refreshInFlight = null
    }
  })()

  return refreshInFlight
}

function isAuthPath(url: string): boolean {
  return AUTH_PATHS.some((path) => url.startsWith(path))
}

async function send(url: string, options: RequestInit): Promise<Response> {
  const headers = new Headers(options.headers)
  headers.set('Accept-Language', currentLanguage())
  if (options.body && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json')
  }
  const token = getAccessToken()
  if (token && !isAuthPath(url)) {
    headers.set('Authorization', `Bearer ${token}`)
  }
  if (url.startsWith('/auth/logout') || url.startsWith('/auth/refresh')) {
    Object.entries(CSRF_HEADER).forEach(([key, value]) => headers.set(key, value))
  }
  return fetch(url, { ...options, headers, credentials: 'include' })
}

/** Fetch with envelope parsing, one silent refresh + retry on 401, and session events. */
export async function request(
  url: string,
  options: RequestInit = {},
): Promise<{ response: Response; text: string }> {
  const hadSession = getAccessToken() !== null
  let response = await send(url, options)

  if (response.status === 401 && !isAuthPath(url)) {
    const refreshed = await refreshOnce()
    if (!refreshed) {
      setAccessToken(null)
      if (hadSession) {
        emitSessionEvent('session-expired')
      }
      throw new ApiError({ status: 401, code: 'AUTH_REFRESH_INVALID', message: 'Session expired' })
    }
    response = await send(url, options)
  }

  const text = await response.text()
  if (response.status === 503) {
    emitSessionEvent('maintenance')
  }
  return { response, text }
}

/** Orval mutator: returns the parsed envelope, throws ApiError for any failure. */
export async function customFetch<T>(url: string, options: RequestInit = {}): Promise<T> {
  const { response, text } = await request(url, options)
  const { body, error } = parseEnvelope(response.status, text)
  if (error) {
    throw error
  }
  return { data: body, status: response.status, headers: response.headers } as T
}

/** A large export is prepared in the background instead of being sent at once. */
export type ExportQueued = { queued: true; rows: number; estimateSeconds: number }

/**
 * Downloads a file (CSV export) using the same auth/refresh handling.
 * When the server prepares the file in the background it returns that notice instead and nothing is downloaded.
 */
export async function downloadFile(
  url: string,
  fallbackName: string,
  init?: { method?: 'POST'; body?: unknown },
): Promise<ExportQueued | null> {
  const headers = new Headers()
  const token = getAccessToken()
  if (token) {
    headers.set('Authorization', `Bearer ${token}`)
  }
  const request = (): RequestInit => {
    if (init?.body !== undefined) {
      headers.set('Content-Type', 'application/json')
    }
    return {
      credentials: 'include',
      headers,
      method: init?.method,
      body: init?.body === undefined ? undefined : JSON.stringify(init.body),
    }
  }
  let response = await fetch(url, request())
  if (response.status === 401 && (await refreshOnce())) {
    headers.set('Authorization', `Bearer ${getAccessToken() ?? ''}`)
    response = await fetch(url, request())
  }
  if (!response.ok) {
    const { error } = parseEnvelope(response.status, await response.text())
    throw error ?? new ApiError({ status: response.status, code: 'UNKNOWN', message: 'Download failed' })
  }
  if ((response.headers.get('Content-Type') ?? '').includes('json')) {
    const body = (await response.json()) as {
      data?: { queued?: boolean; rows?: number; estimateSeconds?: number }
    }
    if (body.data?.queued) {
      return { queued: true, rows: body.data.rows ?? 0, estimateSeconds: body.data.estimateSeconds ?? 0 }
    }
    throw new ApiError({ status: response.status, code: 'UNKNOWN', message: 'Download failed' })
  }
  const blob = await response.blob()
  const disposition = response.headers.get('Content-Disposition') ?? ''
  const match = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(disposition)
  const name = match?.[1] ? decodeURIComponent(match[1]) : fallbackName
  const link = document.createElement('a')
  link.href = URL.createObjectURL(blob)
  link.download = name
  link.click()
  URL.revokeObjectURL(link.href)
  return null
}
