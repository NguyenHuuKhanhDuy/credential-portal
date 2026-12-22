import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { PermissionGroupDto } from '@/shared/api/generated/models'
import { Badge } from '@/shared/ui/controls'
import { Perm, PermGroup, PermResource } from '@/shared/ui/domain'
import { fold } from '@/shared/lib/fold'
import { useGrants } from '../useGrants'

/** code -> scope (null when the permission has no data scope); a missing key means not granted. */
export type Grants = Map<string, string | null>

const SCOPES = ['Own', 'Department', 'Company']

export function PermissionMatrix({
  groups,
  draft,
  saved,
  locked: allLocked,
  staffOnly,
  higher,
  collapsed,
  query,
  grantedOnly,
  onChange,
}: {
  groups: PermissionGroupDto[]
  draft: Grants
  saved: Grants
  locked: boolean
  /** A staff-only role cannot hold permissions of the admin group: the API drops them on save. */
  staffOnly?: boolean
  /** The role holds more than the caller does, so the whole matrix is view only. */
  higher?: boolean
  collapsed?: boolean
  query: string
  grantedOnly: boolean
  onChange: (next: Grants) => void
}) {
  const { t } = useTranslation('admin')
  const [closed, setClosed] = useState<Set<string>>(
    () => new Set(collapsed ? groups.map((g) => g.key ?? '') : []),
  )
  const needle = fold(query.trim())
  const grants = useGrants()
  const beyond = (code: string) => !allLocked && !grants.canGrant(code)
  /** In a view-only higher role, the permissions the caller lacks are the ones marked. */
  const missing = (code: string) =>
    !!higher &&
    draft.has(code) &&
    (!grants.canGrant(code) || grants.beyondScope(code, draft.get(code) ?? 'Own'))

  const set = (code: string, on: boolean, supportsScope: boolean) => {
    const next = new Map(draft)
    if (on) next.set(code, supportsScope ? (saved.get(code) ?? 'Own') : null)
    else next.delete(code)
    onChange(next)
  }

  return (
    <>
      {groups.map((group) => {
        const locked = allLocked || (!!staffOnly && group.key === 'admin')
        const all = group.permissions ?? []
        const on = all.filter((p) => draft.has(p.code ?? '')).length
        const visible = all.filter((p) => {
          if (grantedOnly && !draft.has(p.code ?? '')) return false
          return !needle || fold(`${p.title ?? ''} ${p.description ?? ''} ${p.code ?? ''}`).includes(needle)
        })
        if ((needle || grantedOnly) && visible.length === 0) return null
        const resources = [...new Set(visible.map((p) => p.section ?? ''))]
        const open = !closed.has(group.key ?? '')
        return (
          <PermGroup
            key={group.key}
            name={group.name}
            tag={group.tagLabel ?? group.tag}
            desc={group.description}
            countLabel={t('roles.groupCount', { on, total: all.length })}
            percent={all.length ? Math.round((on / all.length) * 100) : 0}
            open={open}
            onToggle={() => {
              const next = new Set(closed)
              if (next.has(group.key ?? '')) next.delete(group.key ?? '')
              else next.add(group.key ?? '')
              setClosed(next)
            }}
          >
            {resources.map((resource) => {
              const items = visible.filter((p) => (p.section ?? '') === resource)
              const sectionName = items[0]?.sectionName ?? resource
              const onCount = items.filter((p) => draft.has(p.code ?? '')).length
              // "Select all" only reaches what the caller can give.
              const open_ = items.filter((p) => !beyond(p.code ?? ''))
              const openOn = open_.filter((p) => draft.has(p.code ?? '')).length
              const allOn = open_.length > 0 && openOn === open_.length
              const scoped = items.filter((p) => p.supportsScope && draft.has(p.code ?? ''))
              const scopeValues = new Set(scoped.map((p) => draft.get(p.code ?? '')))
              const hasScope = items.some((p) => p.supportsScope)
              return (
                <PermResource
                  key={resource}
                  name={<span className="ui-perm-res__name">{sectionName}</span>}
                  checked={onCount === items.length}
                  mixed={onCount > 0 && onCount < items.length}
                  readOnly={higher}
                  selectAllLabel={t('roles.selectAll', { name: sectionName })}
                  countLabel={`${onCount}/${items.length}`}
                  onToggleAll={() => {
                    if (locked) return
                    const next = new Map(draft)
                    open_.forEach((p) => {
                      if (allOn) next.delete(p.code ?? '')
                      else if (!next.has(p.code ?? '')) next.set(p.code ?? '', p.supportsScope ? 'Own' : null)
                    })
                    onChange(next)
                  }}
                  scope={
                    hasScope
                      ? {
                          label: t('roles.scope'),
                          value: scopeValues.size === 1 ? String([...scopeValues][0]) : 'Own',
                          disabled: locked || scoped.length === 0,
                          options: SCOPES.map((value) => ({ value, label: t(`roles.scopes.${value}`) })),
                          listOptions:
                            grants.restricted && !allLocked
                              ? SCOPES.map((value) => ({
                                  value,
                                  title: t(`roles.scopes.${value}`),
                                  sub: t(`grants.scopeSubs.${value}`),
                                  reason: scoped.some((p) => grants.beyondScope(p.code ?? '', value))
                                    ? t('grants.scopeBeyond')
                                    : undefined,
                                }))
                              : undefined,
                          onChange: (value) => {
                            const next = new Map(draft)
                            scoped.forEach((p) => next.set(p.code ?? '', value))
                            onChange(next)
                          },
                        }
                      : undefined
                  }
                >
                  {items.map((p) => {
                    const code = p.code ?? ''
                    let diff: 'added' | 'removed' | undefined
                    if (draft.has(code) && !saved.has(code)) {
                      diff = 'added'
                    } else if (!draft.has(code) && saved.has(code)) {
                      diff = 'removed'
                    }
                    return (
                      <Perm
                        key={code}
                        id={`perm-${code}`}
                        title={p.title ?? code}
                        desc={p.description}
                        badges={
                          <>
                            {p.sensitive ? (
                              <Badge tone="warning" small>
                                {t('roles.sensitive')}
                              </Badge>
                            ) : null}
                            {p.irreversible ? (
                              <Badge tone="danger" small>
                                {t('roles.irreversible')}
                              </Badge>
                            ) : null}
                          </>
                        }
                        checked={draft.has(code)}
                        diff={diff}
                        diffLabel={diff === 'added' ? t('roles.diffAdd') : t('roles.diffRemove')}
                        locked={locked}
                        beyond={beyond(code) || missing(code) ? t('grants.permTip') : undefined}
                        readOnly={higher}
                        onChange={(value) => set(code, value, !!p.supportsScope)}
                      />
                    )
                  })}
                </PermResource>
              )
            })}
          </PermGroup>
        )
      })}
      <p className="ui-meta">{t('roles.meta')}</p>
    </>
  )
}
