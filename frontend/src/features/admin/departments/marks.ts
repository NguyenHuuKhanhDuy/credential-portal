import type { DepartmentNode } from '@/shared/api/generated/models'

type Tint = 1 | 2 | 3 | 4 | 5 | 6

/** Two-letter mark shown in the department badge (first letters of the code). */
export function markOf(node: { code?: string | null }): string {
  const letters = (node.code ?? '').replace(/[^A-Za-z0-9]/g, '')
  return letters.slice(0, 2).toUpperCase() || '?'
}

/** Stable tint derived from the first letter of the code, so a department keeps its colour. */
export function tintOf(node: Pick<DepartmentNode, 'code'>): Tint {
  const first = (node.code ?? '').charCodeAt(0) || 0
  const tint = first % 6
  return (tint === 0 ? 6 : tint) as Tint
}
