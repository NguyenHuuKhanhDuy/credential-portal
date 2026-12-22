import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import {
  getApiDepartmentsIdMembers,
  postApiDepartments,
  putApiDepartmentsId,
  useGetApiDepartmentsId,
} from '@/shared/api/generated/endpoints/departments/departments'
import type { DepartmentDetail, DepartmentMemberDto, DepartmentNode } from '@/shared/api/generated/models'
import { hasPermission, useAuth } from '@/shared/auth/authStore'
import { ConflictHint, StaleAlert } from '@/shared/realtime/StaleAlert'
import { isStaleError, useRecordSync } from '@/shared/realtime/useRecordSync'
import { errorText } from '@/shared/i18n'
import { Button, Input, Select, Textarea } from '@/shared/ui/controls'
import { Alert } from '@/shared/ui/feedback'
import { IconEdit, IconPlus } from '@/shared/ui/icons'
import { Dialog } from '@/shared/ui/overlays'
import { indentedName } from './tree'

const NAME_MAX = 100
const CODE_MAX = 20
const MAX_DEPTH = 3
const CODE_PATTERN = /^[A-Za-z0-9]+(-[A-Za-z0-9]+)*$/

type FormProps = {
  onClose: () => void
  editing: DepartmentDetail | null
  /** Parent preselected when a sub-department is created from a row menu. */
  parentId?: string | null
  nodes: DepartmentNode[]
  onSaved: (id: string, created: boolean, name: string) => void
}

/** Creates a department, or edits its name, code, place in the tree and head. */
export function DepartmentFormDialog({ open, ...rest }: FormProps & { open: boolean }) {
  if (!open) {
    return null
  }

  return <DepartmentForm {...rest} />
}

/** Ids of a node and everything below it. */
function subtreeOf(id: string, nodes: DepartmentNode[]): DepartmentNode[] {
  const result: DepartmentNode[] = []
  const stack = [id]
  while (stack.length > 0) {
    const current = stack.pop() ?? ''
    for (const n of nodes) {
      if (n.id === current || n.parentId === current) {
        if (!result.includes(n)) {
          result.push(n)
          stack.push(n.id ?? '')
        }
      }
    }
  }
  return result
}

function DepartmentForm({ onClose, editing: opened, parentId, nodes, onSaved }: FormProps) {
  const { t } = useTranslation('admin')
  const { me } = useAuth()
  const canAssignHead = hasPermission(me, 'departments.assign_head')
  // The dialog was opened with one reading; the live one says when someone else has saved since.
  const live = useGetApiDepartmentsId(opened?.id ?? '', { query: { enabled: !!opened?.id } })
  const fresh = live.data?.data.data
  const editing = opened && fresh && (fresh.version ?? 0) >= (opened.version ?? 0) ? fresh : opened
  const [name, setName] = useState(() => editing?.name ?? '')
  const [code, setCode] = useState(() => editing?.code ?? '')
  const [description, setDescription] = useState(() => editing?.description ?? '')
  const [parent, setParent] = useState(() => editing?.parentId ?? parentId ?? '')
  const [head, setHead] = useState(() => editing?.headId ?? '')
  const [members, setMembers] = useState<DepartmentMemberDto[]>([])
  const [nameError, setNameError] = useState<string | null>(null)
  const [codeError, setCodeError] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)

  const sync = useRecordSync({
    type: 'department',
    id: editing?.id,
    server: editing
      ? {
          values: {
            name: editing.name ?? '',
            code: editing.code ?? '',
            description: editing.description ?? '',
            parent: editing.parentId ?? '',
            head: editing.headId ?? '',
          },
          version: editing.version,
          by: editing.versionedBy,
          at: editing.versionedAt,
        }
      : null,
    draft: { name, code, description, parent, head },
    apply: (values) => {
      setName(values.name)
      setCode(values.code)
      setDescription(values.description)
      setParent(values.parent)
      setHead(values.head)
    },
    refetch: () => live.refetch(),
    saving,
  })

  const editingId = editing?.id
  useEffect(() => {
    if (!editingId || !canAssignHead) {
      return
    }
    let cancelled = false
    void getApiDepartmentsIdMembers(editingId, { includeChildren: true, Limit: 100 }).then((result) => {
      if (!cancelled) {
        setMembers(result.data.data ?? [])
      }
    })
    return () => {
      cancelled = true
    }
  }, [editingId, canAssignHead])

  const below = editing?.id ? subtreeOf(editing.id, nodes) : []
  const height = below.reduce((max, n) => Math.max(max, (n.depth ?? 1) - (editing?.depth ?? 1)), 0)
  const parentOptions = nodes.filter((n) => {
    if (below.some((b) => b.id === n.id)) {
      return false
    }
    return (n.depth ?? 1) + 1 + height <= MAX_DEPTH
  })

  const trimmed = name.trim()
  const trimmedCode = code.trim()

  const submit = async () => {
    setError(null)
    setNameError(null)
    setCodeError(null)
    if (!trimmed) {
      setNameError(t('departments.form.required'))
      return
    }
    if (!trimmedCode) {
      setCodeError(t('departments.form.codeRequired'))
      return
    }
    if (!CODE_PATTERN.test(trimmedCode)) {
      setCodeError(t('departments.form.codeInvalid'))
      return
    }
    const others = nodes.filter((n) => n.id !== editing?.id)
    if (others.some((n) => (n.name ?? '').toLowerCase() === trimmed.toLowerCase())) {
      setNameError(t('departments.form.nameTaken', { name: trimmed }))
      return
    }
    if (others.some((n) => (n.code ?? '').toLowerCase() === trimmedCode.toLowerCase())) {
      setCodeError(t('departments.form.codeTaken', { code: trimmedCode.toUpperCase() }))
      return
    }

    setSaving(true)
    try {
      if (editing?.id) {
        await putApiDepartmentsId(editing.id, {
          name: trimmed,
          code: trimmedCode,
          description: description.trim() || null,
          parentId: parent || null,
          headUserId: head || null,
          version: sync.version,
        })
        onSaved(editing.id, false, trimmed)
      } else {
        const result = await postApiDepartments({
          name: trimmed,
          code: trimmedCode,
          description: description.trim() || null,
          parentId: parent || null,
        })
        onSaved(result.data.data?.id ?? '', true, trimmed)
      }
      onClose()
    } catch (e) {
      if (isStaleError(e)) {
        await live.refetch()
      } else if (e instanceof ApiError && e.code === 'DEPARTMENT_NAME_EXISTS') {
        setNameError(t('departments.form.nameTaken', { name: trimmed }))
      } else if (e instanceof ApiError && e.code === 'DEPARTMENT_CODE_EXISTS') {
        setCodeError(t('departments.form.codeTaken', { code: trimmedCode.toUpperCase() }))
      } else {
        setError(e instanceof ApiError ? errorText(e.code, e.message) : errorText('NETWORK'))
      }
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
      icon={editing ? <IconEdit /> : <IconPlus strokeWidth={2} />}
      iconTone="primary"
      title={
        editing ? t('departments.form.editTitle', { name: editing.name }) : t('departments.form.createTitle')
      }
      description={editing ? t('departments.form.editDesc') : t('departments.form.createDesc')}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            {t('departments.form.cancel')}
          </Button>
          <Button
            variant="primary"
            loading={saving}
            disabled={!trimmed || !trimmedCode || !!sync.stale}
            onClick={() => void submit()}
          >
            {editing ? t('departments.form.editSubmit') : t('departments.form.createSubmit')}
          </Button>
        </>
      }
    >
      {error ? <Alert tone="danger">{error}</Alert> : null}
      {sync.stale ? <StaleAlert stale={sync.stale} what="department" onLoad={sync.load} /> : null}
      <div className="ui-field">
        <div className="ui-label-row">
          <label className="ui-label" htmlFor="dept-name">
            {t('departments.form.name')}
            <span className="ui-label__req">*</span>
          </label>
          <span className="ui-field__count">
            {name.length}/{NAME_MAX}
          </span>
        </div>
        <Input
          id="dept-name"
          maxLength={NAME_MAX}
          placeholder={t('departments.form.namePlaceholder')}
          value={name}
          invalid={!!nameError}
          aria-describedby={nameError ? 'dept-name-error' : undefined}
          onChange={(e) => {
            setName(e.target.value)
            setNameError(null)
          }}
        />
        {nameError ? (
          <span id="dept-name-error" className="ui-help ui-help--error">
            {nameError}
          </span>
        ) : null}
        <ConflictHint conflict={sync.conflictFor('name')} />
      </div>
      <div className="ui-field">
        <label className="ui-label" htmlFor="dept-code">
          {t('departments.form.code')}
          <span className="ui-label__req">*</span>
        </label>
        <Input
          id="dept-code"
          className="ui-mono"
          maxLength={CODE_MAX}
          placeholder={t('departments.form.codePlaceholder')}
          value={code}
          invalid={!!codeError}
          aria-describedby="dept-code-help"
          onChange={(e) => {
            setCode(e.target.value.toUpperCase())
            setCodeError(null)
          }}
        />
        <span id="dept-code-help" className={codeError ? 'ui-help ui-help--error' : 'ui-help'}>
          {codeError ?? t('departments.form.codeHelp')}
        </span>
        <ConflictHint conflict={sync.conflictFor('code')} />
      </div>
      <div className="ui-field">
        <label className="ui-label" htmlFor="dept-parent">
          {t('departments.form.parent')}
        </label>
        <Select id="dept-parent" value={parent} onChange={(e) => setParent(e.target.value)}>
          <option value="">{t('departments.form.parentNone')}</option>
          {parentOptions.map((n) => (
            <option key={n.id} value={n.id}>
              {indentedName(n)}
            </option>
          ))}
        </Select>
        <ConflictHint conflict={sync.conflictFor('parent') ? { theirs: {} } : null} />
      </div>
      <div className="ui-field">
        <label className="ui-label" htmlFor="dept-desc">
          {t('departments.form.description')}{' '}
          <span className="ui-muted">{t('departments.form.optional')}</span>
        </label>
        <Textarea
          id="dept-desc"
          rows={2}
          maxLength={500}
          placeholder={t('departments.form.descriptionPlaceholder')}
          value={description}
          onChange={(e) => setDescription(e.target.value)}
        />
        <ConflictHint conflict={sync.conflictFor('description')} />
      </div>
      {editing && canAssignHead ? (
        <div className="ui-field">
          <label className="ui-label" htmlFor="dept-head">
            {t('departments.form.head')}
          </label>
          <Select id="dept-head" value={head} onChange={(e) => setHead(e.target.value)}>
            <option value="">{t('departments.form.headNone')}</option>
            {members.map((m) => (
              <option key={m.id} value={m.id}>
                {m.fullName}
              </option>
            ))}
          </Select>
          <span className="ui-help">{t('departments.form.headHelp')}</span>
          <ConflictHint conflict={sync.conflictFor('head') ? { theirs: {} } : null} />
        </div>
      ) : null}
    </Dialog>
  )
}
