import { describe, expect, it } from 'vitest'
import { canUseAdminSite, hasPermission } from './authStore'

describe('permission helpers', () => {
  const me = { permissions: ['users.view', 'users.lock'] }

  it('checks exact permission codes', () => {
    expect(hasPermission(me, 'users.lock')).toBe(true)
    expect(hasPermission(me, 'roles.view')).toBe(false)
    expect(hasPermission(null, 'users.view')).toBe(false)
  })

  it('treats any admin-area permission as admin site access', () => {
    expect(canUseAdminSite(me)).toBe(true)
    expect(canUseAdminSite({ permissions: [] })).toBe(false)
    expect(canUseAdminSite(null)).toBe(false)
  })
})
