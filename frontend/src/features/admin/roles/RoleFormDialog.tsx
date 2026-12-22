import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import { postApiRoles, putApiRolesId, useGetApiRolesId } from '@/shared/api/generated/endpoints/roles/roles'
import { useGrants } from '../useGrants'
import type { RoleDetail, RoleListItem } from '@/shared/api/generated/models'
import { ConflictHint, StaleAlert } from '@/shared/realtime/StaleAlert'
import { isStaleError, useRecordSync } from '@/shared/realtime/useRecordSync'
import { errorText } from '@/shared/i18n'
import { Button, Input, Select, Textarea } from '@/shared/ui/controls'
import { Alert } from '@/shared/ui/feedback'
import { IconCheck, IconEdit, IconPlus } from '@/shared/ui/icons'
import { Dialog } from '@/shared/ui/overlays'

const NAME_MAX = 40

type Audience = 'both' | 'staff'

function AudienceOption({
  pressed,
  title,
  sub,
  onClick,
}: {
  pressed: boolean
  title: string
  sub: string
  onClick: () => void
}) {
  return (
    <button type="button" className="ui-option ui-option--compact" aria-pressed={pressed} onClick={onClick}>
      <span className="ui-option__text">
        <span className="ui-option__title">{title}</span>
        <span className="ui-option__sub">{sub}</span>
      </span>
      <span className="ui-option__mark">{pressed ? <IconCheck /> : null}</span>
    </button>
  )
}

/** Creates a role (optionally copying another) or edits name, description and where an existing role can be used. */
export function RoleFormDialog({ open, ...rest }: RoleFormProps & { open: boolean }) {
  if (!open) {
    return null
  }

  return <RoleForm {...rest} />
}

type RoleFormProps = {
  onClose: () => void
  editing: RoleDetail | null
  roles: RoleListItem[]
  cloneFrom?: string | null
  initialName?: string
  onSaved: (id: string) => void
}

function RoleForm({ onClose, editing: opened, roles, cloneFrom, initialName, onSaved }: RoleFormProps) {
  const { t } = useTranslation('admin')
  const source = roles.find((r) => r.id === cloneFrom)
  // The dialog was opened with one reading; the live one says when someone else has saved since.
  const live = useGetApiRolesId(opened?.id ?? '', { query: { enabled: !!opened?.id } })
  const fresh = live.data?.data.data
  const editing = opened && fresh && (fresh.version ?? 0) >= (opened.version ?? 0) ? fresh : opened
  const [name, setName] = useState(
    () =>
      editing?.name ??
      (source ? `${source.name ?? ''} ${t('roles.form.copySuffix')}` : (initialName ?? '')).slice(
        0,
        NAME_MAX,
      ),
  )
  const [description, setDescription] = useState(() => editing?.description ?? source?.description ?? '')
  const [audience, setAudience] = useState<Audience>(() =>
    (editing?.audience ?? source?.audience) === 'both' ? 'both' : 'staff',
  )
  const [copyFrom, setCopyFrom] = useState(() => cloneFrom ?? '')
  const [nameError, setNameError] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)
  const sync = useRecordSync({
    type: 'role',
    id: editing?.id,
    server: editing
      ? {
          values: {
            name: editing.name ?? '',
            description: editing.description ?? '',
            audience: (editing.audience === 'both' ? 'both' : 'staff') as Audience,
          },
          version: editing.version,
          by: editing.versionedBy,
          at: editing.versionedAt,
        }
      : null,
    draft: { name, description, audience },
    apply: (values) => {
      setName(values.name)
      setDescription(values.description)
      setAudience(values.audience)
    },
    refetch: () => live.refetch(),
    saving,
  })

  const close = () => {
    onClose()
  }

  const grants = useGrants()
  const copyable = roles.filter((r) => !(r.isSystem && r.audience === 'both') && grants.canAssign(r.id))
  const copySource = roles.find((r) => r.id === copyFrom)
  const wasBoth = editing?.audience === 'both'
  const losesAdminAccess = !!editing && wasBoth && audience === 'staff' && (editing.memberCount ?? 0) > 0
  const trimmed = name.trim()

  const submit = async () => {
    setError(null)
    setNameError(null)
    if (!trimmed) {
      setNameError(t('roles.form.required'))
      return
    }
    const taken = roles.some(
      (r) => r.id !== editing?.id && (r.name ?? '').toLowerCase() === trimmed.toLowerCase(),
    )
    if (taken) {
      setNameError(t('roles.form.nameTaken', { name: trimmed }))
      return
    }

    setSaving(true)
    try {
      if (editing?.id) {
        await putApiRolesId(editing.id, {
          name: trimmed,
          description: description.trim() || null,
          permissions: editing.permissions ?? [],
          audience,
          version: sync.version,
        })
        onSaved(editing.id)
      } else {
        const result = await postApiRoles({
          name: trimmed,
          description: description.trim() || null,
          permissions: [],
          copyFromRoleId: copyFrom || null,
          audience,
        })
        onSaved(result.data.data?.id ?? '')
      }
      close()
    } catch (e) {
      if (isStaleError(e)) {
        await live.refetch()
      } else if (e instanceof ApiError && e.code === 'ROLE_NAME_EXISTS') {
        setNameError(t('roles.form.nameTaken', { name: trimmed }))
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
          close()
        }
      }}
      icon={editing ? <IconEdit /> : <IconPlus strokeWidth={2} />}
      iconTone="primary"
      title={editing ? t('roles.form.editTitle', { name: editing.name }) : t('roles.form.createTitle')}
      description={editing ? t('roles.form.editDesc') : t('roles.form.createDesc')}
      footer={
        <>
          <Button variant="secondary" onClick={close}>
            {t('roles.form.cancel')}
          </Button>
          <Button
            variant="primary"
            loading={saving}
            disabled={!trimmed || !!sync.stale}
            onClick={() => void submit()}
          >
            {editing ? t('roles.form.editSubmit') : t('roles.form.createSubmit')}
          </Button>
        </>
      }
    >
      {error ? <Alert tone="danger">{error}</Alert> : null}
      {sync.stale ? <StaleAlert stale={sync.stale} what="role" onLoad={sync.load} /> : null}
      <div className="ui-field">
        <div className="ui-label-row">
          <label className="ui-label" htmlFor="role-name">
            {t('roles.form.name')}
            <span className="ui-label__req">*</span>
          </label>
          <span className="ui-field__count">
            {name.length}/{NAME_MAX}
          </span>
        </div>
        <Input
          id="role-name"
          maxLength={NAME_MAX}
          placeholder={t('roles.form.namePlaceholder')}
          value={name}
          invalid={!!nameError}
          aria-describedby={nameError ? 'role-name-error' : undefined}
          onChange={(e) => {
            setName(e.target.value)
            setNameError(null)
          }}
        />
        {nameError ? (
          <span id="role-name-error" className="ui-help ui-help--error">
            {nameError}
          </span>
        ) : null}
        <ConflictHint conflict={sync.conflictFor('name')} />
      </div>
      <div className="ui-field">
        <label className="ui-label" htmlFor="role-desc">
          {t('roles.form.description')} <span className="ui-muted">{t('roles.form.optional')}</span>
        </label>
        <Textarea
          id="role-desc"
          rows={2}
          placeholder={t('roles.form.descriptionPlaceholder')}
          value={description}
          onChange={(e) => setDescription(e.target.value)}
        />
        <ConflictHint conflict={sync.conflictFor('description')} />
      </div>
      <div className="ui-field">
        <span className="ui-label" id="role-site">
          {t('roles.form.site')}
        </span>
        <div className="ui-grid ui-grid--2" role="group" aria-labelledby="role-site">
          <AudienceOption
            pressed={audience === 'both'}
            title={t('roles.form.siteBoth')}
            sub={t('roles.form.siteBothSub')}
            onClick={() => setAudience('both')}
          />
          <AudienceOption
            pressed={audience === 'staff'}
            title={t('roles.form.siteStaff')}
            sub={t('roles.form.siteStaffSub')}
            onClick={() => setAudience('staff')}
          />
        </div>
        <ConflictHint conflict={sync.conflictFor('audience') ? { theirs: {} } : null} />
      </div>
      {editing ? null : (
        <div className="ui-field">
          <label className="ui-label" htmlFor="role-start">
            {t('roles.form.start')}
          </label>
          <Select id="role-start" value={copyFrom} onChange={(e) => setCopyFrom(e.target.value)}>
            <option value="">{t('roles.form.startNone')}</option>
            {copyable.map((r) => (
              <option key={r.id} value={r.id}>
                {t('roles.form.startCopy', { name: r.name })}
              </option>
            ))}
          </Select>
          <span className="ui-help">
            {copySource
              ? t('roles.form.startCopyHelp', {
                  count: copySource.permissionCount ?? 0,
                  name: copySource.name,
                })
              : t('roles.form.startHelp')}
          </span>
        </div>
      )}
      {losesAdminAccess ? (
        <Alert
          tone="warning"
          role="status"
          title={t('roles.form.lockoutTitle', { count: editing?.memberCount ?? 0 })}
        >
          {t('roles.form.lockoutText')}
        </Alert>
      ) : null}
    </Dialog>
  )
}
