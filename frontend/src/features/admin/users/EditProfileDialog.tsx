import { useQueryClient } from '@tanstack/react-query'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import { putApiUsersId } from '@/shared/api/generated/endpoints/users/users'
import type { UserDetail } from '@/shared/api/generated/models'
import { ConflictHint, StaleAlert } from '@/shared/realtime/StaleAlert'
import { isStaleError, useRecordSync } from '@/shared/realtime/useRecordSync'
import { errorText } from '@/shared/i18n'
import { Button, Input } from '@/shared/ui/controls'
import { useToast } from '@/shared/ui/feedback'
import { IconEdit } from '@/shared/ui/icons'
import { Dialog } from '@/shared/ui/overlays'
import { registerPendingWork } from '@/shared/lib/pendingWork'

const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

/** The given name is the last word of a Vietnamese full name ("Trần Quốc Bảo" -> "Bảo"). */
export function firstName(fullName: string | null | undefined): string {
  const parts = (fullName ?? '').trim().split(/\s+/)
  return parts[parts.length - 1] ?? ''
}

/** Edits name, sign-in email, phone and job title; the department and the role are changed elsewhere. */
export function EditProfileDialog({
  user,
  onClose,
  onDone,
}: {
  user: UserDetail | null
  onClose: () => void
  onDone: () => Promise<void>
}) {
  return user ? <EditProfileForm key={user.id} user={user} onClose={onClose} onDone={onDone} /> : null
}

function EditProfileForm({
  user,
  onClose,
  onDone,
}: {
  user: UserDetail
  onClose: () => void
  onDone: () => Promise<void>
}) {
  const { t } = useTranslation('admin')
  const toast = useToast()
  const [fullName, setFullName] = useState(user.fullName ?? '')
  const [email, setEmail] = useState(user.email ?? '')
  const [phone, setPhone] = useState(user.phoneNumber ?? '')
  const [jobTitle, setJobTitle] = useState(user.jobTitle ?? '')
  const [touched, setTouched] = useState(false)
  const [busy, setBusy] = useState(false)
  const [emailError, setEmailError] = useState<string | null>(null)

  const queryClient = useQueryClient()
  const sync = useRecordSync({
    type: 'user',
    id: user.id,
    server: {
      values: {
        fullName: user.fullName ?? '',
        email: user.email ?? '',
        phone: user.phoneNumber ?? '',
        jobTitle: user.jobTitle ?? '',
      },
      version: user.version,
      by: user.versionedBy,
      at: user.versionedAt,
    },
    draft: { fullName, email, phone, jobTitle },
    apply: (values) => {
      setFullName(values.fullName)
      setEmail(values.email)
      setPhone(values.phone)
      setJobTitle(values.jobTitle)
    },
    refetch: () =>
      queryClient.invalidateQueries({
        predicate: (q) =>
          typeof q.queryKey[0] === 'string' && q.queryKey[0].startsWith(`/api/users/${user.id}`),
      }),
    saving: busy,
  })
  const base = sync.base
  const fieldNames = {
    fullName: t('userDetail.editDialog.fullName'),
    email: t('userDetail.editDialog.email'),
    phone: t('userDetail.editDialog.phone'),
    jobTitle: t('userDetail.editDialog.jobTitle'),
  }
  const theirs = {
    fullName: user.fullName ?? '',
    email: user.email ?? '',
    phone: user.phoneNumber ?? '',
    jobTitle: user.jobTitle ?? '',
  }
  const theirChanges = (Object.keys(fieldNames) as Array<keyof typeof fieldNames>)
    .filter((key) => theirs[key] !== base[key])
    .map((key) =>
      t('realtime:stale.fieldChanged', {
        field: fieldNames[key],
        value: theirs[key] || t('realtime:stale.empty'),
      }),
    )
  const emailValue = email.trim()
  const emailChanged = emailValue.toLowerCase() !== base.email.toLowerCase()
  const emailInvalid = emailValue.length === 0 || !EMAIL_PATTERN.test(emailValue)
  const missing = touched && fullName.trim().length === 0
  const emailMessage =
    emailError ?? (touched && emailInvalid ? t('userDetail.editDialog.emailInvalid') : null)
  const unchanged =
    fullName.trim() === base.fullName &&
    !emailChanged &&
    phone.trim() === base.phone &&
    jobTitle.trim() === base.jobTitle
  const name = firstName(user.fullName)
  const emailLocked = user.canManage === false
  const pendingLabel = t('userDetail.editDialog.title', { name: user.fullName ?? '' })
  useEffect(() => {
    if (unchanged) {
      return undefined
    }
    return registerPendingWork(pendingLabel)
  }, [unchanged, pendingLabel])

  const save = async () => {
    if (fullName.trim().length === 0 || emailInvalid) {
      setTouched(true)
      return
    }
    setBusy(true)
    setEmailError(null)
    try {
      await putApiUsersId(user.id ?? '', {
        fullName: fullName.trim(),
        email: emailChanged ? emailValue : null,
        phoneNumber: phone.trim() || null,
        jobTitle: jobTitle.trim() || null,
        departmentId: user.departmentId ?? null,
        version: sync.version,
      })
      toast.show({
        tone: 'success',
        title: emailChanged
          ? t('userDetail.editDialog.doneEmail', { email: emailValue })
          : t('userDetail.editDialog.done'),
      })
      onClose()
      await onDone()
    } catch (e) {
      if (isStaleError(e)) {
        await onDone()
        return
      }
      const message = e instanceof ApiError ? errorText(e.code, e.message) : errorText('NETWORK')
      if (e instanceof ApiError && (e.code === 'USER_EMAIL_TAKEN_BY' || e.code === 'FIELD_EMAIL_INVALID')) {
        setEmailError(message)
      } else {
        toast.show({
          tone: 'danger',
          title: t('common:feedback.saveFailed'),
          text: `${message} ${t('common:feedback.inputKept')}`,
          actionLabel: t('common:feedback.retry'),
          onAction: () => void save(),
        })
      }
    } finally {
      setBusy(false)
    }
  }

  return (
    <Dialog
      open
      onOpenChange={(open) => {
        if (!open) {
          onClose()
        }
      }}
      size="md"
      icon={<IconEdit />}
      iconTone="primary"
      title={t('userDetail.editDialog.title', { name: user.fullName ?? '' })}
      description={
        emailLocked ? t('grants.editDesc', { first: name }) : t('userDetail.editDialog.desc', { name })
      }
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            {t('userDetail.editDialog.cancel')}
          </Button>
          <Button
            variant="primary"
            loading={busy}
            disabled={unchanged || !!emailError || !!sync.stale}
            onClick={() => void save()}
          >
            {t('userDetail.editDialog.save')}
          </Button>
        </>
      }
    >
      {sync.stale ? (
        <StaleAlert
          stale={sync.stale}
          what="user"
          title={t('realtime:stale.titleUser', {
            by: sync.stale.by ?? t('realtime:stale.someone'),
            name,
          })}
          text={[...theirChanges, t('realtime:stale.text')].join(' ')}
          onLoad={sync.load}
        />
      ) : null}
      <div className="ui-field">
        <label className="ui-label" htmlFor="ue-name">
          {t('userDetail.editDialog.fullName')}
          <span className="ui-label__req" aria-hidden="true">
            *
          </span>
        </label>
        <Input
          id="ue-name"
          invalid={missing}
          value={fullName}
          maxLength={150}
          onChange={(e) => setFullName(e.target.value)}
        />
        {missing ? (
          <span className="ui-help ui-help--error" role="alert">
            {t('userDetail.editDialog.required')}
          </span>
        ) : null}
        <ConflictHint conflict={sync.conflictFor('fullName')} />
      </div>
      <div className={emailChanged ? 'ui-field is-dirty' : 'ui-field'}>
        <label className="ui-label" htmlFor="ue-mail">
          {t('userDetail.editDialog.email')}
          {emailLocked ? null : (
            <span className="ui-label__req" aria-hidden="true">
              *
            </span>
          )}
        </label>
        <Input
          id="ue-mail"
          type="email"
          invalid={!!emailMessage}
          aria-describedby="ue-mail-help"
          value={email}
          maxLength={256}
          readOnly={emailLocked}
          aria-disabled={emailLocked || undefined}
          onChange={(e) => {
            setEmail(e.target.value)
            setEmailError(null)
          }}
        />
        {emailMessage ? (
          <span id="ue-mail-help" className="ui-help ui-help--error" role="alert">
            {emailMessage}
          </span>
        ) : (
          <span id="ue-mail-help" className="ui-help">
            {emailLocked
              ? t('grants.editEmailHelp', { first: name })
              : t('userDetail.editDialog.emailHelp', { name })}
          </span>
        )}
        <ConflictHint conflict={sync.conflictFor('email')} />
      </div>
      <div className="ui-grid ui-grid--2">
        <div className="ui-field">
          <label className="ui-label" htmlFor="ue-phone">
            {t('userDetail.editDialog.phone')}
          </label>
          <Input
            id="ue-phone"
            type="tel"
            value={phone}
            maxLength={30}
            onChange={(e) => setPhone(e.target.value)}
          />
          <ConflictHint conflict={sync.conflictFor('phone')} />
        </div>
        <div className="ui-field">
          <label className="ui-label" htmlFor="ue-title">
            {t('userDetail.editDialog.jobTitle')}
          </label>
          <Input
            id="ue-title"
            value={jobTitle}
            maxLength={150}
            onChange={(e) => setJobTitle(e.target.value)}
          />
          <ConflictHint conflict={sync.conflictFor('jobTitle')} />
        </div>
      </div>
    </Dialog>
  )
}
