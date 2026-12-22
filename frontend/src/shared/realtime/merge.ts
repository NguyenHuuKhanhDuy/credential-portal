/** Form values by field name. Arrays are treated as sets, so their order never counts as a change. */
export type FormValues = Record<string, unknown>

/** A stable text form of a value, for comparing drafts with what the server holds. */
export function canonical(value: unknown): string {
  return JSON.stringify(value, (_key, item: unknown) => {
    if (Array.isArray(item)) {
      return [...item].sort()
    }
    if (item && typeof item === 'object') {
      return Object.fromEntries(Object.entries(item).sort(([a], [b]) => a.localeCompare(b)))
    }
    return item
  })
}

export type Conflict = { mine: unknown; theirs: unknown }

/**
 * Brings a draft made on `base` onto `theirs`: fields the user did not touch follow the new version,
 * fields only the user touched are kept, and fields both changed keep the user's value and are reported.
 */
export function mergeDraft<V extends FormValues>(
  base: V,
  theirs: V,
  mine: V,
): { values: V; conflicts: Record<string, Conflict> } {
  const values: FormValues = {}
  const conflicts: Record<string, Conflict> = {}
  for (const key of new Set([...Object.keys(base), ...Object.keys(theirs), ...Object.keys(mine)])) {
    const before = canonical(base[key])
    let value = mine[key]
    if (canonical(mine[key]) === before) {
      value = theirs[key]
    } else if (canonical(theirs[key]) !== before && canonical(theirs[key]) !== canonical(mine[key])) {
      conflicts[key] = { mine: mine[key], theirs: theirs[key] }
    }
    if (value !== undefined) {
      values[key] = value
    }
  }
  return { values: values as V, conflicts }
}
