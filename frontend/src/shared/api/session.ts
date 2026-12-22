type Listener = () => void

let accessToken: string | null = null
let revoked = false
const listeners = new Map<string, Set<Listener>>()

export function getAccessToken(): string | null {
  return accessToken
}

export function setAccessToken(token: string | null): void {
  accessToken = token
  if (token) {
    revoked = false
  }
}

/** The server ended this session: drop the token and do not offer to sign in again in place. */
export function markSessionRevoked(): void {
  accessToken = null
  revoked = true
}

export function isSessionRevoked(): boolean {
  return revoked
}

export type SessionEvent = 'session-expired' | 'maintenance'

export function onSessionEvent(event: SessionEvent, listener: Listener): () => void {
  const set = listeners.get(event) ?? new Set<Listener>()
  set.add(listener)
  listeners.set(event, set)
  return () => {
    set.delete(listener)
  }
}

export function emitSessionEvent(event: SessionEvent): void {
  listeners.get(event)?.forEach((listener) => listener())
}
