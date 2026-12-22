import type { TFunction } from 'i18next'
import { useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import { postApiDepartmentsIdMoveMembers } from '@/shared/api/generated/endpoints/departments/departments'
import { useGetApiUsers } from '@/shared/api/generated/endpoints/users/users'
import type { DepartmentNode } from '@/shared/api/generated/models'
import { errorText } from '@/shared/i18n'
import {
  Avatar,
  Button,
  Checkbox,
  Choice,
  initialsOf,
  InputWithIcon,
  Select,
  toneFor,
} from '@/shared/ui/controls'
import { Alert } from '@/shared/ui/feedback'
import { IconSearch, IconUserPlus, IconUsers } from '@/shared/ui/icons'
import { Dialog } from '@/shared/ui/overlays'
import {
  choicesComplete,
  type HeadChoices,
  HeadReplacementFields,
  leavingHeads,
  toReplacements,
} from './HeadReplacement'
import { indentedName } from './tree'

export type MemberRef = { id: string; name: string }

type MoveProps = {
  open: boolean
  members: MemberRef[]
  nodes: DepartmentNode[]
  onClose: () => void
  onDone: (count: number, targetName: string) => void
}

/** Moves the selected people into another department (design: "Chuyển N người sang phòng khác"). */
export function MoveMembersDialog({ open, ...rest }: MoveProps) {
  if (!open) {
    return null
  }

  return <MoveMembers {...rest} />
}

function namesLine(t: TFunction<'admin'>, members: MemberRef[]): string {
  const first = members[0]?.name ?? ''
  const second = members[1]?.name ?? ''
  if (members.length === 1) {
    return t('departments.move.names1', { first })
  }
  if (members.length === 2) {
    return t('departments.move.names2', { first, second })
  }
  return t('departments.move.namesMany', { first, second, count: members.length - 2 })
}

function MoveMembers({ members, nodes, onClose, onDone }: Omit<MoveProps, 'open'>) {
  const { t } = useTranslation('admin')
  const [target, setTarget] = useState(() => nodes[0]?.id ?? '')
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [choices, setChoices] = useState<HeadChoices>({})
  const leaving = useMemo(() => leavingHeads(nodes, members, target), [nodes, members, target])
  const moverIds = useMemo(() => members.map((m) => m.id), [members])
  const decided = choicesComplete(leaving, choices)

  const submit = async () => {
    setSaving(true)
    setError(null)
    try {
      await postApiDepartmentsIdMoveMembers(target, {
        userIds: members.map((m) => m.id),
        headReplacements: toReplacements(leaving, choices),
      })
      onDone(members.length, nodes.find((n) => n.id === target)?.name ?? '')
      onClose()
    } catch (e) {
      setError(e instanceof ApiError ? errorText(e.code, e.message) : errorText('NETWORK'))
    } finally {
      setSaving(false)
    }
  }

  return (
    <Dialog
      open
      onOpenChange={(next) => {
        if (!next) {
          onClose()
        }
      }}
      icon={<IconUsers />}
      iconTone="primary"
      title={t('departments.move.title', { count: members.length })}
      description={namesLine(t, members)}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            {t('departments.move.cancel')}
          </Button>
          <Button
            variant="primary"
            loading={saving}
            disabled={!target || !decided}
            onClick={() => void submit()}
          >
            {t('departments.move.submit', { count: members.length })}
          </Button>
        </>
      }
    >
      {error ? <Alert tone="danger">{error}</Alert> : null}
      <div className="ui-field">
        <label className="ui-label" htmlFor="mv-to">
          {t('departments.move.to')}
          <span className="ui-label__req">*</span>
        </label>
        <Select id="mv-to" value={target} onChange={(e) => setTarget(e.target.value)}>
          {nodes.map((n) => (
            <option key={n.id} value={n.id}>
              {indentedName(n)}
            </option>
          ))}
        </Select>
      </div>
      <HeadReplacementFields
        leaving={leaving}
        moverIds={moverIds}
        choices={choices}
        onChange={(id, value) => setChoices((c) => ({ ...c, [id]: value }))}
      />
      <Alert tone="info" role="status">
        {t('departments.move.info')}
      </Alert>
    </Dialog>
  )
}

type AddProps = {
  open: boolean
  department: DepartmentNode
  nodes: DepartmentNode[]
  onClose: () => void
  onDone: (count: number, targetName: string) => void
}

/** Picks people from the whole company to move into the open department. */
export function AddMembersDialog({ open, ...rest }: AddProps) {
  if (!open) {
    return null
  }

  return <AddMembers {...rest} />
}

/** Ids of a department and every department below it. */
function subtreeIds(nodes: DepartmentNode[], rootId: string): Set<string> {
  const ids = new Set([rootId])
  let grew = true
  while (grew) {
    grew = false
    for (const n of nodes) {
      if (n.parentId && ids.has(n.parentId) && !ids.has(n.id ?? '')) {
        ids.add(n.id ?? '')
        grew = true
      }
    }
  }
  return ids
}

function AddMembers({ department, nodes, onClose, onDone }: Omit<AddProps, 'open'>) {
  const { t } = useTranslation('admin')
  const [query, setQuery] = useState('')
  const [selected, setSelected] = useState<Map<string, { name: string; department: string }>>(new Map())
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [choices, setChoices] = useState<HeadChoices>({})

  const list = useGetApiUsers({ Search: query.trim() || undefined, Sort: 'name', Page: 1, Limit: 50 })
  const inside = useMemo(() => subtreeIds(nodes, department.id ?? ''), [nodes, department.id])
  const candidates = (list.data?.data.data ?? []).filter(
    (u) => !u.departmentId || !inside.has(u.departmentId),
  )

  const movers = useMemo(() => [...selected].map(([id, info]) => ({ id, name: info.name })), [selected])
  const moverIds = useMemo(() => movers.map((m) => m.id), [movers])
  const leaving = useMemo(
    () => leavingHeads(nodes, movers, department.id ?? ''),
    [nodes, movers, department.id],
  )
  const decided = choicesComplete(leaving, choices)
  const first = [...selected.values()][0]

  const toggle = (id: string, name: string, from: string) => {
    const next = new Map(selected)
    if (next.has(id)) {
      next.delete(id)
    } else {
      next.set(id, { name, department: from })
    }
    setSelected(next)
  }

  const submit = async () => {
    setSaving(true)
    setError(null)
    try {
      await postApiDepartmentsIdMoveMembers(department.id ?? '', {
        userIds: moverIds,
        headReplacements: toReplacements(leaving, choices),
      })
      onDone(selected.size, department.name ?? '')
      onClose()
    } catch (e) {
      setError(e instanceof ApiError ? errorText(e.code, e.message) : errorText('NETWORK'))
    } finally {
      setSaving(false)
    }
  }

  return (
    <Dialog
      open
      onOpenChange={(next) => {
        if (!next) {
          onClose()
        }
      }}
      size="md"
      icon={<IconUserPlus />}
      iconTone="primary"
      title={t('departments.add.title', { name: department.name })}
      description={t('departments.add.desc')}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            {t('departments.add.cancel')}
          </Button>
          <Button
            variant="primary"
            loading={saving}
            disabled={selected.size === 0 || !decided}
            onClick={() => void submit()}
          >
            {t('departments.add.submit', { count: selected.size })}
          </Button>
        </>
      }
    >
      {error ? <Alert tone="danger">{error}</Alert> : null}
      <div className="ui-input-wrap ui-search">
        <InputWithIcon
          icon={<IconSearch />}
          wrapClassName=""
          aria-label={t('departments.add.searchLabel')}
          placeholder={t('departments.add.search')}
          value={query}
          onChange={(e) => setQuery(e.target.value)}
        />
      </div>
      {candidates.length === 0 && list.isSuccess ? (
        <p className="ui-muted">{t('departments.add.none')}</p>
      ) : null}
      <div className="ui-stack ui-stack--sm" role="group" aria-label={t('departments.add.results')}>
        {candidates.map((u) => (
          <Choice
            key={u.id}
            control={
              <>
                <Checkbox
                  checked={selected.has(u.id ?? '')}
                  aria-label={t('departments.add.selectRow', { name: u.fullName })}
                  onChange={() => toggle(u.id ?? '', u.fullName ?? '', u.department ?? '')}
                />
                <Avatar size="sm" initials={initialsOf(u.fullName ?? '')} tone={toneFor(u.id ?? '')} />
              </>
            }
            title={u.fullName}
            desc={
              u.department
                ? t('departments.add.current', { name: u.department })
                : t('departments.add.unplaced')
            }
          />
        ))}
      </div>
      <HeadReplacementFields
        leaving={leaving}
        moverIds={moverIds}
        choices={choices}
        onChange={(id, value) => setChoices((c) => ({ ...c, [id]: value }))}
      />
      <Alert tone="info" role="note">
        <span dangerouslySetInnerHTML={{ __html: t('departments.add.warning') }} />
        {first?.department
          ? ` ${t('departments.add.leaves', { name: first.name, department: first.department })}`
          : ''}{' '}
        {t('departments.add.hidden', { name: department.name })}
      </Alert>
    </Dialog>
  )
}
