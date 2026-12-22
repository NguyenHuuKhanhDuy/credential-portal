import { useSyncExternalStore } from 'react'

/** What the person has open and not saved yet, so the idle warning can say what they would lose. */
let works: string[] = []
const listeners = new Set<() => void>()

function emit(): void {
  listeners.forEach((listener) => listener())
}

/** Registers a label while unsaved work exists; call the returned function when it is saved or closed. */
export function registerPendingWork(label: string): () => void {
  works = [...works, label]
  emit()
  return () => {
    const index = works.indexOf(label)
    if (index >= 0) {
      works = [...works.slice(0, index), ...works.slice(index + 1)]
      emit()
    }
  }
}

export function usePendingWork(): string[] {
  return useSyncExternalStore(
    (listener) => {
      listeners.add(listener)
      return () => listeners.delete(listener)
    },
    () => works,
  )
}
