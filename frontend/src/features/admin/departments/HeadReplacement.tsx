import { useEffect, useMemo } from 'react'
import { useTranslation } from 'react-i18next'
import { useGetApiDepartmentsIdMembers } from '@/shared/api/generated/endpoints/departments/departments'
import type { DepartmentNode, HeadReplacement } from '@/shared/api/generated/models'
import { hasPermission, useAuth } from '@/shared/auth/authStore'
import { Select } from '@/shared/ui/controls'
import { firstName } from '../users/EditProfileDialog'

export type Mover = { id: string; name: string }

/** A department that loses its head because the head is among the people being moved out. */
export type LeavingHead = { department: DepartmentNode; head: Mover }

/** Head decisions by department id: '' leaves the position empty, otherwise the id of the new head. */
export type HeadChoices = Record<string, string>

/** Departments that need a decision: their head is among the people moving to another department. */
export function leavingHeads(nodes: DepartmentNode[], movers: Mover[], targetId: string): LeavingHead[] {
  const result: LeavingHead[] = []
  for (const department of nodes) {
    const head = movers.find((m) => m.id === department.headId)
    if (head && department.id !== targetId) {
      result.push({ department, head })
    }
  }
  return result
}

export function toReplacements(leaving: LeavingHead[], choices: HeadChoices): HeadReplacement[] {
  return leaving.map((l) => ({
    departmentId: l.department.id ?? '',
    userId: choices[l.department.id ?? ''] || null,
  }))
}

export function choicesComplete(leaving: LeavingHead[], choices: HeadChoices): boolean {
  return leaving.every((l) => choices[l.department.id ?? ''] !== undefined)
}

type FieldsProps = {
  leaving: LeavingHead[]
  moverIds: string[]
  choices: HeadChoices
  onChange: (departmentId: string, value: string) => void
}

/** One required select per department that loses its head. */
export function HeadReplacementFields({ leaving, moverIds, choices, onChange }: FieldsProps) {
  return (
    <>
      {leaving.map((l) => (
        <HeadChoice
          key={l.department.id}
          item={l}
          moverIds={moverIds}
          value={choices[l.department.id ?? '']}
          onChange={(value) => onChange(l.department.id ?? '', value)}
        />
      ))}
    </>
  )
}

function HeadChoice({
  item,
  moverIds,
  value,
  onChange,
}: {
  item: LeavingHead
  moverIds: string[]
  value: string | undefined
  onChange: (value: string) => void
}) {
  const { t } = useTranslation('admin')
  const { me } = useAuth()
  const canAssign = hasPermission(me, 'departments.assign_head')
  const departmentId = item.department.id ?? ''
  const members = useGetApiDepartmentsIdMembers(departmentId, { includeChildren: true, Page: 1, Limit: 100 })
  const candidates = useMemo(
    () => (members.data?.data.data ?? []).filter((m) => !moverIds.includes(m.id ?? '')),
    [members.data, moverIds],
  )
  const ready = members.isSuccess
  const fallback = canAssign ? (candidates[0]?.id ?? '') : ''

  useEffect(() => {
    if (ready && value === undefined) {
      onChange(fallback)
    }
  }, [ready, value, fallback, onChange])

  const inputId = `head-${departmentId}`
  const name = firstName(item.head.name)
  return (
    <div className="ui-field">
      <label className="ui-label" htmlFor={inputId}>
        {t('headReplacement.label', { department: item.department.name, name })}
        <span className="ui-label__req">*</span>
      </label>
      <Select id={inputId} value={value ?? ''} disabled={!ready} onChange={(e) => onChange(e.target.value)}>
        <option value="">{t('headReplacement.empty')}</option>
        {candidates.map((m) => (
          <option key={m.id} value={m.id} disabled={!canAssign}>
            {m.fullName}
          </option>
        ))}
      </Select>
      <span className="ui-help">
        {t('headReplacement.help', { department: item.department.name, name })}
        {canAssign ? '' : ` ${t('headReplacement.noPermission')}`}
      </span>
    </div>
  )
}
