import { HubConnectionBuilder, LogLevel, type HubConnection } from '@microsoft/signalr'
import { useSyncExternalStore } from 'react'
import { refreshOnce } from '../api/http'
import { getAccessToken } from '../api/session'

export type RecordType = 'user' | 'role' | 'department' | 'settings' | 'emailTemplate' | 'credentialLink'

export type RealtimeEvents = {
  'notification.new': {
    id: string
    type: string
    args: Record<string, string>
    path: string | null
    actionRequired: boolean
  }
  'export.ready': { id: string; fileName: string; size: number; hours: number }
  'session.revoked': { reason: string; by: string | null; at: string }
  'permissions.changed': { by: string | null; at: string }
  'entity.changed': { type: RecordType; id: string; version: number; by: string | null; at: string }
  /** Raised by this module after a lost connection came back: events may have been missed. */
  reconnected: undefined
}

const EVENTS = [
  'notification.new',
  'export.ready',
  'session.revoked',
  'permissions.changed',
  'entity.changed',
] as const

/** Nothing is shown for a short drop; after these delays the top bar says so. */
export const RECONNECTING_AFTER_MS = 10_000
export const OFFLINE_AFTER_MS = 120_000
const RETRY_MS = [500, 2000, 5000, 10_000]
const OFFLINE_RETRY_MS = 30_000

export type ConnectionState = { connected: boolean; notice: 'reconnecting' | 'offline' | null }

let state: ConnectionState = { connected: false, notice: null }
const stateListeners = new Set<() => void>()

function setState(next: Partial<ConnectionState>): void {
  state = { ...state, ...next }
  stateListeners.forEach((listener) => listener())
}

function subscribe(listener: () => void): () => void {
  stateListeners.add(listener)
  return () => {
    stateListeners.delete(listener)
  }
}

export function useConnectionState(): ConnectionState {
  return useSyncExternalStore(
    subscribe,
    () => state,
    () => state,
  )
}

type Listener<K extends keyof RealtimeEvents> = (payload: RealtimeEvents[K]) => void
const listeners = new Map<keyof RealtimeEvents, Set<Listener<never>>>()

export function onRealtime<K extends keyof RealtimeEvents>(event: K, listener: Listener<K>): () => void {
  const set = listeners.get(event) ?? new Set<Listener<never>>()
  set.add(listener as Listener<never>)
  listeners.set(event, set)
  return () => {
    set.delete(listener as Listener<never>)
  }
}

export function emitRealtime<K extends keyof RealtimeEvents>(event: K, payload: RealtimeEvents[K]): void {
  listeners.get(event)?.forEach((listener) => (listener as Listener<K>)(payload))
}

let hub: HubConnection | null = null
let wanted = false
let connectedBefore = false
let attempt = 0
let retryTimer: number | undefined
let noticeTimers: number[] = []
/** How many screens show each record; the server is told once per record. */
const watched = new Map<string, { type: RecordType; id: string; count: number }>()

function expiresSoon(token: string): boolean {
  try {
    const payload = JSON.parse(atob(token.split('.')[1]!.replace(/-/g, '+').replace(/_/g, '/'))) as {
      exp?: number
    }
    return !!payload.exp && payload.exp * 1000 - Date.now() < 30_000
  } catch {
    return false
  }
}

async function accessToken(): Promise<string> {
  const token = getAccessToken()
  if (!token || expiresSoon(token)) {
    await refreshOnce()
  }
  return getAccessToken() ?? ''
}

function invoke(method: 'Watch' | 'Unwatch', type: RecordType, id: string): void {
  if (state.connected) {
    void hub?.invoke(method, type, id).catch(() => {
      /* the next reconnect watches again */
    })
  }
}

function clearTimers(): void {
  window.clearTimeout(retryTimer)
  noticeTimers.forEach((timer) => window.clearTimeout(timer))
  noticeTimers = []
}

function lost(): void {
  setState({ connected: false })
  if (noticeTimers.length === 0) {
    noticeTimers = [
      window.setTimeout(() => setState({ notice: 'reconnecting' }), RECONNECTING_AFTER_MS),
      window.setTimeout(() => setState({ notice: 'offline' }), OFFLINE_AFTER_MS),
    ]
  }
  const delay = state.notice === 'offline' ? OFFLINE_RETRY_MS : (RETRY_MS[attempt] ?? RETRY_MS.at(-1)!)
  attempt += 1
  window.clearTimeout(retryTimer)
  retryTimer = window.setTimeout(() => void connect(), delay)
}

async function connect(): Promise<void> {
  if (!wanted) {
    return
  }
  const connection = new HubConnectionBuilder()
    .withUrl('/hubs/realtime', { accessTokenFactory: accessToken })
    .configureLogging(LogLevel.None)
    .build()
  EVENTS.forEach((event) => connection.on(event, (payload) => emitRealtime(event, payload)))
  connection.onclose(() => {
    if (hub === connection && wanted) {
      lost()
    }
  })
  hub = connection
  try {
    await connection.start()
  } catch {
    if (hub === connection && wanted) {
      lost()
    }
    return
  }
  if (hub !== connection || !wanted) {
    void connection.stop()
    return
  }
  clearTimers()
  attempt = 0
  setState({ connected: true, notice: null })
  watched.forEach(({ type, id }) => invoke('Watch', type, id))
  if (connectedBefore) {
    emitRealtime('reconnected', undefined)
  }
  connectedBefore = true
}

export function startRealtime(): void {
  if (wanted) {
    return
  }
  wanted = true
  void connect()
}

export function stopRealtime(): void {
  wanted = false
  connectedBefore = false
  attempt = 0
  clearTimers()
  const current = hub
  hub = null
  setState({ connected: false, notice: null })
  void current?.stop()
}

export function retryRealtime(): void {
  window.clearTimeout(retryTimer)
  attempt = 0
  void connect()
}

/** Asks for entity.changed events of one record; returns the function that stops asking. */
export function watchRecord(type: RecordType, id: string): () => void {
  const key = `${type}:${id}`
  const entry = watched.get(key) ?? { type, id, count: 0 }
  entry.count += 1
  watched.set(key, entry)
  if (entry.count === 1) {
    invoke('Watch', type, id)
  }
  return () => {
    entry.count -= 1
    if (entry.count === 0) {
      watched.delete(key)
      invoke('Unwatch', type, id)
    }
  }
}
