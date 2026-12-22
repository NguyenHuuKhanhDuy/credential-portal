import { useGetMeGrants } from '@/shared/api/generated/endpoints/me/me'
import type { RoleListItem } from '@/shared/api/generated/models'

const SCOPE_RANK: Record<string, number> = { own: 0, department: 1, company: 2 }

/**
 * What the signed-in person may hand out. Administrators, and the moment before the answer arrives, are unrestricted:
 * the server checks every request anyway.
 */
export function useGrants() {
  const query = useGetMeGrants({ query: { refetchOnMount: 'always' } })
  const data = query.data?.data.data
  const restricted = !!data && !data.isAdministrator
  const assignable = new Set(data?.assignableRoleIds ?? [])
  const held = new Map((data?.permissions ?? []).map((p) => [p.code ?? '', p.maxScope ?? null]))

  return {
    restricted,
    canAssign: (roleId: string | null | undefined) => !restricted || assignable.has(roleId ?? ''),
    canGrant: (code: string) => !restricted || held.has(code),
    /** True when the scope (Own, Department, Company) is wider than what the caller holds for this permission. */
    beyondScope: (code: string, scope: string) =>
      restricted && (SCOPE_RANK[scope.toLowerCase()] ?? 0) > (SCOPE_RANK[held.get(code) ?? 'own'] ?? 0),
    departmentLimited: restricted && !!data?.departmentLimited,
    departmentId: data?.departmentId ?? null,
  }
}

/** The first role a picker should start on: one the caller can actually give. */
export function firstAssignable(roles: RoleListItem[], canAssign: (id: string) => boolean): string {
  return roles.find((r) => canAssign(r.id ?? ''))?.id ?? ''
}
