import { describe, expect, it } from 'vitest'
import { canonical, mergeDraft } from './merge'

describe('mergeDraft', () => {
  it('takes their value where the user changed nothing and keeps what only the user changed', () => {
    const base = { name: 'Bảo', phone: '1', email: 'a@x' }
    const merged = mergeDraft(base, { ...base, phone: '2' }, { ...base, email: 'b@x' })

    expect(merged.values).toEqual({ name: 'Bảo', phone: '2', email: 'b@x' })
    expect(merged.conflicts).toEqual({})
  })

  it('keeps the user value and reports a field both changed', () => {
    const merged = mergeDraft({ phone: '1' }, { phone: '2' }, { phone: '3' })

    expect(merged.values).toEqual({ phone: '3' })
    expect(merged.conflicts).toEqual({ phone: { mine: '3', theirs: '2' } })
  })

  it('does not report a field both changed to the same value', () => {
    expect(mergeDraft({ a: 1 }, { a: 2 }, { a: 2 }).conflicts).toEqual({})
  })

  it('handles keys that appear or disappear, such as permissions', () => {
    const base: Record<string, unknown> = { 'users.view': 'company', 'roles.view': true }
    const theirs = { 'users.view': 'company' }
    const mine = { 'users.view': 'company', 'roles.view': true, 'audit.view': true }

    expect(mergeDraft(base, theirs, mine).values).toEqual({ 'users.view': 'company', 'audit.view': true })
  })
})

describe('canonical', () => {
  it('ignores the order of set-like arrays', () => {
    expect(canonical({ langs: ['vi', 'en'] })).toBe(canonical({ langs: ['en', 'vi'] }))
  })
})
