import type { DepartmentNode } from '@/shared/api/generated/models'
import { fold } from '@/shared/lib/fold'

export type TreeRow = {
  node: DepartmentNode
  open: boolean
  match: boolean
}

export const ROOTS_PER_PAGE = 10

/** Parents of a node, nearest first. */
function ancestorsOf(node: DepartmentNode, byId: Map<string, DepartmentNode>): DepartmentNode[] {
  const chain: DepartmentNode[] = []
  let current = node.parentId ? byId.get(node.parentId) : undefined
  while (current) {
    chain.push(current)
    current = current.parentId ? byId.get(current.parentId) : undefined
  }
  return chain
}

/**
 * Rows to show for the tree table. Nodes come in tree order. A search keeps the matches and their parents and opens
 * those parents, so a hit inside a collapsed branch is visible.
 */
export function visibleRows(nodes: DepartmentNode[], expanded: Set<string>, query: string): TreeRow[] {
  const needle = fold(query.trim())
  const byId = new Map(nodes.map((n) => [n.id ?? '', n]))

  if (!needle) {
    return nodes
      .filter((n) => ancestorsOf(n, byId).every((a) => expanded.has(a.id ?? '')))
      .map((node) => ({ node, open: expanded.has(node.id ?? ''), match: false }))
  }

  const matches = new Set(
    nodes.filter((n) => fold(`${n.name ?? ''} ${n.code ?? ''}`).includes(needle)).map((n) => n.id ?? ''),
  )
  const opened = new Set<string>()
  for (const n of nodes) {
    if (matches.has(n.id ?? '')) {
      ancestorsOf(n, byId).forEach((a) => opened.add(a.id ?? ''))
    }
  }

  return nodes
    .filter((n) => matches.has(n.id ?? '') || opened.has(n.id ?? ''))
    .map((node) => ({ node, open: opened.has(node.id ?? ''), match: matches.has(node.id ?? '') }))
}

/** Splits rows into pages of whole top-level branches so a branch is never cut in half. */
export function pageOfRows(
  rows: TreeRow[],
  page: number,
): { rows: TreeRow[]; totalPages: number; roots: number } {
  const roots = rows.filter((r) => !r.node.parentId).length
  const totalPages = Math.max(1, Math.ceil(roots / ROOTS_PER_PAGE))
  const current = Math.min(Math.max(page, 1), totalPages)
  let rootIndex = -1
  const slice = rows.filter((r) => {
    if (!r.node.parentId) {
      rootIndex += 1
    }
    return rootIndex >= (current - 1) * ROOTS_PER_PAGE && rootIndex < current * ROOTS_PER_PAGE
  })
  return { rows: slice, totalPages, roots }
}

/** Option label with a dash prefix per level below the top, as the design shows in the move dialog. */
export function indentedName(node: DepartmentNode): string {
  const depth = Math.max(1, node.depth ?? 1)
  return `${'—'.repeat(depth - 1)}${depth > 1 ? ' ' : ''}${node.name ?? ''}`
}
