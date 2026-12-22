import { useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import { putMeProfile } from '@/shared/api/generated/endpoints/me/me'
import { reloadMe, useAuth } from '@/shared/auth/authStore'
import { currentLanguage, errorText } from '@/shared/i18n'
import { Avatar, Badge, Button, initialsOf, Input, toneFor } from '@/shared/ui/controls'
import { DescriptionList } from '@/shared/ui/admin'
import { collectChanges, diffField, useUnsavedChanges } from '@/shared/ui/UnsavedBar'
import { useToast } from '@/shared/ui/feedback'
import { IconUpload } from '@/shared/ui/icons'
import { Setting, SettingsSection } from '@/shared/ui/layout'
import { SectionHead } from './SectionHead'

const MAX_AVATAR_BYTES = 250_000

function readAsDataUrl(file: File): Promise<string> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader()
    reader.onload = () => resolve(String(reader.result))
    reader.onerror = () => reject(new Error('read'))
    reader.readAsDataURL(file)
  })
}

export function ProfileSection() {
  const { me } = useAuth()
  if (!me) {
    return null
  }
  return <ProfileForm key={me.id} />
}

function ProfileForm() {
  const { t } = useTranslation('admin')
  const { t: tc } = useTranslation()
  const { me } = useAuth()
  const toast = useToast()
  const fileRef = useRef<HTMLInputElement>(null)
  const [fullName, setFullName] = useState(me?.fullName ?? '')
  const [phone, setPhone] = useState(me?.phoneNumber ?? '')
  const [avatar, setAvatar] = useState<string | null>(me?.avatarUrl ?? null)
  const [saving, setSaving] = useState(false)

  const sync = useRecordSync({
    type: 'user',
    id: me?.id,
    server: {
      values: {
        fullName: me?.fullName ?? '',
        phone: me?.phoneNumber ?? '',
        avatar: me?.avatarUrl ?? null,
      },
      version: me?.version,
      by: me?.versionedBy,
      at: me?.versionedAt,
    },
    draft: { fullName, phone, avatar },
    apply: (values) => {
      setFullName(values.fullName)
      setPhone(values.phone)
      setAvatar(values.avatar)
    },
    refetch: reloadMe,
    saving,
  })
  const base = sync.base

  const text = (value: unknown) => String(value) || tc('unsaved.empty')
  const changes = collectChanges([
    diffField('pf-name', t('account.profile.info.fullName'), base.fullName, fullName.trim(), text),
    diffField('pf-phone', t('account.profile.info.phone'), base.phone, phone.trim(), text),
    diffField('set-avatar', t('account.profile.avatar.title'), base.avatar, avatar ?? null, (value) =>
      value ? tc('unsaved.changed') : tc('unsaved.empty'),
    ),
  ])

  const pick = async (file: File | undefined) => {
    if (!file) {
      return
    }
    if (!['image/png', 'image/jpeg'].includes(file.type)) {
      toast.show({ tone: 'danger', title: t('account.profile.avatar.type') })
      return
    }
    if (file.size > MAX_AVATAR_BYTES) {
      toast.show({ tone: 'danger', title: t('account.profile.avatar.size') })
      return
    }
    setAvatar(await readAsDataUrl(file))
  }

  const save = async () => {
    setSaving(true)
    try {
      await putMeProfile({
        fullName: fullName.trim(),
        phoneNumber: phone.trim() || null,
        avatarUrl: avatar,
        version: sync.version,
      })
      await reloadMe()
      sync.accept()
      toast.show({ tone: 'success', title: t('account.saved') })
      return true
    } catch (error) {
      if (isStaleError(error)) {
        await reloadMe()
        return false
      }
      toast.show({
        tone: 'danger',
        title: error instanceof ApiError ? errorText(error.code, error.message) : errorText('NETWORK'),
      })
      return false
    } finally {
      setSaving(false)
    }
  }

  const { isDirty, bar } = useUnsavedChanges({
    changes,
    onSave: save,
    onDiscard: sync.discard,
    saving,
    saveDisabled: !fullName.trim() || !!sync.stale,
    meta: sync.stale ? `· ${t('realtime:stale.saveBlocked')}` : t('account.profile.appliesNow'),
    saveLabel: t('account.profile.submit'),
    discardLabel: t('account.profile.discard'),
  })

  const name = me?.fullName ?? ''
  return (
    <>
      <SectionHead section="profile" />
      {sync.stale ? <StaleAlert stale={sync.stale} what="profile" onLoad={sync.load} /> : null}
      <SettingsSection>
        <Setting
          id="set-avatar"
          dirty={isDirty('set-avatar')}
          title={t('account.profile.avatar.title')}
          desc={t('account.profile.avatar.desc')}
        >
          <div className="ui-upload">
            <Avatar
              size="lg"
              initials={initialsOf(name)}
              tone={toneFor(me?.id ?? '')}
              src={avatar ?? undefined}
            />
            <input
              ref={fileRef}
              type="file"
              hidden
              accept="image/png,image/jpeg"
              data-testid="avatar-file"
              onChange={(e) => {
                void pick(e.target.files?.[0])
                e.target.value = ''
              }}
            />
            <Button variant="secondary" onClick={() => fileRef.current?.click()}>
              <IconUpload />
              {t('account.profile.avatar.upload')}
            </Button>
            {avatar ? (
              <Button variant="ghost" onClick={() => setAvatar(null)}>
                {t('account.profile.avatar.remove')}
              </Button>
            ) : null}
          </div>
          <ConflictHint conflict={sync.conflictFor('avatar') ? { theirs: {} } : null} />
        </Setting>
        <Setting
          title={t('account.profile.info.title')}
          desc={t('account.profile.info.desc')}
          controlClassName="ui-grid ui-grid--2"
        >
          <div className={isDirty('pf-name') ? 'ui-field is-dirty' : 'ui-field'}>
            <label className="ui-label" htmlFor="pf-name">
              {t('account.profile.info.fullName')}
              <span className="ui-label__req">*</span>
            </label>
            <Input
              id="pf-name"
              value={fullName}
              maxLength={80}
              onChange={(e) => setFullName(e.target.value)}
            />
            <span className="ui-help">{t('account.profile.info.fullNameHelp')}</span>
            <ConflictHint conflict={sync.conflictFor('fullName')} />
          </div>
          <div className={isDirty('pf-phone') ? 'ui-field is-dirty' : 'ui-field'}>
            <label className="ui-label" htmlFor="pf-phone">
              {t('account.profile.info.phone')}
            </label>
            <Input id="pf-phone" value={phone} maxLength={30} onChange={(e) => setPhone(e.target.value)} />
            <span className="ui-help">{t('account.profile.info.phoneHelp')}</span>
            <ConflictHint conflict={sync.conflictFor('phone')} />
          </div>
        </Setting>
        <Setting title={t('account.profile.org.title')} desc={t('account.profile.org.desc')}>
          <DescriptionList
            items={[
              { label: t('account.profile.org.email'), value: me?.email ?? '—' },
              { label: t('account.profile.org.jobTitle'), value: me?.jobTitle || '—' },
              { label: t('account.profile.org.department'), value: me?.department || '—' },
              {
                label: t('account.profile.org.role'),
                value: (me?.roles ?? []).map((role) => (
                  <Badge key={role} tone="primary">
                    {role}
                  </Badge>
                )),
              },
              {
                label: t('account.profile.org.joined'),
                value: me?.joinedAt
                  ? new Intl.DateTimeFormat(currentLanguage() === 'vi' ? 'vi-VN' : 'en-GB').format(
                      new Date(me.joinedAt),
                    )
                  : '—',
              },
            ]}
          />
        </Setting>
      </SettingsSection>
      {bar}
    </>
  )
}
import { ConflictHint, StaleAlert } from '@/shared/realtime/StaleAlert'
import { isStaleError, useRecordSync } from '@/shared/realtime/useRecordSync'
