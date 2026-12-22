import { useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import { postApiUsersInviteBatch } from '@/shared/api/generated/endpoints/users/users'
import type { DepartmentDto, InviteBatchError, RoleListItem } from '@/shared/api/generated/models'
import { errorText } from '@/shared/i18n'
import { Button, Select, Textarea } from '@/shared/ui/controls'
import { Alert, useToast } from '@/shared/ui/feedback'
import { IconUserPlus } from '@/shared/ui/icons'
import { Dialog } from '@/shared/ui/overlays'
import { ListSelect } from '@/shared/ui/listbox'
import { useRoleOptions } from '../roleOptions'
import { firstAssignable, useGrants } from '../useGrants'

const MAX = 20

function parseEmails(text: string): string[] {
  return text
    .split(/\r?\n/)
    .map((line) => line.trim())
    .filter((line) => line.length > 0)
}

/** Invites up to 20 people at once, one email per line, all with the same role and department. */
export function InviteDialog({
  open,
  onOpenChange,
  roles,
  departments,
  onDone,
}: {
  open: boolean
  onOpenChange: (open: boolean) => void
  roles: RoleListItem[]
  departments: DepartmentDto[]
  onDone: () => Promise<void>
}) {
  const { t } = useTranslation('admin')
  const toast = useToast()
  const [text, setText] = useState('')
  const [roleId, setRoleId] = useState('')
  const [departmentId, setDepartmentId] = useState('')
  const [lineErrors, setLineErrors] = useState<InviteBatchError[]>([])
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const emails = useMemo(() => parseEmails(text), [text])
  const defaultRole = roles.find((r) => r.isDefault)
  const tooMany = emails.length > MAX
  const canSend = emails.length > 0 && !tooMany && lineErrors.length === 0
  const grants = useGrants()
  const options = useRoleOptions(roles, grants.canAssign)
  // Left empty the server gives the default role; if the caller cannot give that one, a role has to be named.
  const defaultOpen = !!defaultRole && grants.canAssign(defaultRole.id)
  const sendRoleId = roleId || (defaultOpen ? '' : firstAssignable(roles, grants.canAssign))
  const shownRoleId = sendRoleId || (defaultRole?.id ?? '')
  const ownDepartment = grants.departmentLimited ? (grants.departmentId ?? '') : null
  const sendDepartmentId = ownDepartment ?? departmentId
  const departmentChoices =
    ownDepartment === null ? departments : departments.filter((d) => d.id === ownDepartment)

  const reset = () => {
    setText('')
    setRoleId('')
    setDepartmentId('')
    setLineErrors([])
    setError(null)
  }

  const lineMessage = (e: InviteBatchError): string => {
    const values = { line: e.line, email: e.email, name: e.existingName ?? '' }
    if (e.code === 'email_exists') {
      return t('users.inviteDialog.lineExists', values)
    }
    if (e.code === 'email_duplicate') {
      return t('users.inviteDialog.lineDuplicate', values)
    }
    return t('users.inviteDialog.lineInvalid', values)
  }

  const send = async () => {
    setBusy(true)
    setError(null)
    try {
      const res = await postApiUsersInviteBatch({
        emails,
        roleId: sendRoleId || null,
        departmentId: sendDepartmentId || null,
      })
      const errors = res.data.data?.errors ?? []
      if (errors.length > 0) {
        setLineErrors(errors)
        return
      }
      toast.show({
        tone: 'success',
        title: t('users.inviteDialog.done', { count: res.data.data?.invited ?? emails.length }),
      })
      reset()
      onOpenChange(false)
      await onDone()
    } catch (e) {
      setError(e instanceof ApiError ? errorText(e.code, e.message) : errorText('NETWORK'))
    } finally {
      setBusy(false)
    }
  }

  const invalid = lineErrors.length > 0 || tooMany
  const help = tooMany
    ? t('users.inviteDialog.tooMany')
    : lineErrors.length > 0
      ? lineErrors.map(lineMessage).join(' ')
      : null

  return (
    <Dialog
      open={open}
      onOpenChange={(next) => {
        if (!next) {
          reset()
        }
        onOpenChange(next)
      }}
      icon={<IconUserPlus />}
      iconTone="primary"
      title={t('users.inviteDialog.title')}
      description={t('users.inviteDialog.desc')}
      footer={
        <>
          <Button variant="secondary" onClick={() => onOpenChange(false)}>
            {t('users.inviteDialog.cancel')}
          </Button>
          <Button variant="primary" loading={busy} disabled={!canSend} onClick={() => void send()}>
            {t('users.inviteDialog.submit', { count: emails.length })}
          </Button>
        </>
      }
    >
      {error ? <Alert tone="danger">{error}</Alert> : null}
      <div className="ui-field">
        <div className="ui-label-row">
          <label className="ui-label" htmlFor="iv-mail">
            {t('users.inviteDialog.email')}
            <span className="ui-label__req" aria-hidden="true">
              *
            </span>
          </label>
          <span className="ui-field__count">
            {emails.length}/{MAX}
          </span>
        </div>
        <Textarea
          id="iv-mail"
          className="ui-mono"
          rows={3}
          invalid={invalid}
          value={text}
          onChange={(e) => {
            setText(e.target.value)
            setLineErrors([])
          }}
          aria-describedby="iv-mail-help"
        />
        {help ? (
          <span id="iv-mail-help" className="ui-help ui-help--error" role="alert">
            {help}
          </span>
        ) : (
          <span id="iv-mail-help" className="ui-help">
            {t('users.inviteDialog.emailHelp')}
          </span>
        )}
      </div>
      <div className="ui-field">
        <span className="ui-label" id="iv-role-l">
          {t('users.inviteDialog.role')}
        </span>
        <ListSelect
          labelledBy="iv-role-l"
          value={shownRoleId}
          display={
            !sendRoleId && defaultRole
              ? t('users.inviteDialog.roleDefault', { name: defaultRole.name })
              : undefined
          }
          options={options}
          onChange={(value) => setRoleId(value === defaultRole?.id ? '' : value)}
        />
        <span className="ui-help">
          {options.some((o) => o.reason) ? t('grants.roleHelp') : t('users.inviteDialog.roleHelp')}
        </span>
      </div>
      <div className="ui-field">
        <label className="ui-label" htmlFor="iv-dept">
          {t('users.inviteDialog.department')}
        </label>
        <Select id="iv-dept" value={sendDepartmentId} onChange={(e) => setDepartmentId(e.target.value)}>
          {ownDepartment ? null : <option value="">{t('users.inviteDialog.noDepartment')}</option>}
          {departmentChoices.map((d) => (
            <option key={d.id} value={d.id}>
              {d.name}
            </option>
          ))}
        </Select>
        {ownDepartment === null ? null : <span className="ui-help">{t('grants.departmentHelp')}</span>}
      </div>
    </Dialog>
  )
}
