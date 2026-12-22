import { useEffect, useRef, useState } from 'react'
import { ApiError } from '../api/errors'
import { onRealtime, watchRecord, type RecordType } from './connection'
import { canonical, mergeDraft, type Conflict, type FormValues } from './merge'

export type ServerRecord<V> = {
  values: V
  version: number | undefined
  by: string | null | undefined
  at: string | null | undefined
}

/** The save was refused because the record moved on; the screen loads it again and shows the warning. */
export function isStaleError(error: unknown): boolean {
  return error instanceof ApiError && error.code === 'STALE_VERSION'
}

/** Watches one record and calls back when someone saves it. */
export function useRecordWatch(type: RecordType, id: string | null | undefined, onChanged: () => void): void {
  const callback = useRef(onChanged)
  useEffect(() => {
    callback.current = onChanged
  })
  useEffect(() => {
    if (!id) {
      return undefined
    }
    const unwatch = watchRecord(type, id)
    const off = onRealtime('entity.changed', (event) => {
      if (event.type === type && event.id.toLowerCase() === id.toLowerCase()) {
        callback.current()
      }
    })
    return () => {
      off()
      unwatch()
    }
  }, [type, id])
}

/**
 * Keeps an edit form in step with a record other people can change.
 * While the draft is untouched it follows the server silently. Once edited it stays on the version it was made from,
 * reports `stale`, and `load()` moves the user's changes onto the new version.
 */
export function useRecordSync<V extends FormValues>(options: {
  type: RecordType
  id: string | null | undefined
  server: ServerRecord<V> | null
  draft: V
  apply: (values: V) => void
  refetch: () => unknown
  saving?: boolean
}) {
  const { type, id, server, draft, apply, refetch, saving } = options
  const [held, setHeld] = useState<{ stamp: string; version: number | undefined; values: V } | null>(null)
  const [conflicts, setConflicts] = useState<Record<string, Conflict>>({})

  const stamp = server ? `${id}|${server.version}|${canonical(server.values)}` : null
  const dirty = !!held && canonical(draft) !== canonical(held.values)
  const sameRecord = !!held && held.stamp.startsWith(`${id}|`)
  if (server && stamp && (!held || !sameRecord || (held.stamp !== stamp && !dirty))) {
    setHeld({ stamp, version: server.version, values: server.values })
    setConflicts({})
    apply(server.values)
  }

  useRecordWatch(type, id, () => void refetch())

  const stale =
    !saving && dirty && server && held && server.version !== held.version
      ? { by: server.by ?? null, at: server.at ?? null }
      : null

  const load = () => {
    if (!server || !held || !stamp) {
      return
    }
    const merged = mergeDraft(held.values, server.values, draft)
    setHeld({ stamp, version: server.version, values: server.values })
    setConflicts(merged.conflicts)
    apply(merged.values)
  }

  return {
    /** The values the draft is compared with. */
    base: held?.values ?? server?.values ?? draft,
    /** The version to send with a save. */
    version: held?.version ?? server?.version,
    stale,
    conflicts,
    /** Their value for a field both changed, until the user edits that field again. */
    conflictFor: (key: keyof V & string): { theirs: unknown } | null => {
      const conflict = conflicts[key]
      return conflict && canonical(conflict.mine) === canonical(draft[key]) ? conflict : null
    },
    load,
    /** Call after a successful save and refetch: the form then takes whatever the server holds. */
    accept: () => setHeld(null),
    discard: () => {
      if (server && stamp) {
        setHeld({ stamp, version: server.version, values: server.values })
        setConflicts({})
        apply(server.values)
      }
    },
  }
}
