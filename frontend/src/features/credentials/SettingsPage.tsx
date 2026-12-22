import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { putApiCredentialsSettings } from '@/shared/api/generated/endpoints/credential-setup/credential-setup'
import type { CredentialAuthMode, CredentialSettings } from '@/shared/api/generated/models'
import { ApiError } from '@/shared/api/errors'
import { Field, Input, Select, Skeleton } from '@/shared/ui/controls'
import { useToast } from '@/shared/ui/feedback'
import { Page, PageHead, Setting, SettingsSection } from '@/shared/ui/layout'
import { collectChanges, diffField, useUnsavedChanges } from '@/shared/ui/UnsavedBar'
import { errorText, refreshCredentials } from './common'
import { useCredentialOptions } from './options'

export function CredentialSettingsPage() {
  const { t } = useTranslation('credentials')
  const { settings, stamp } = useCredentialOptions()

  return (
    <Page>
      <PageHead title={t('settings.title')} desc={t('settings.desc')} />
      {settings ? <Form key={stamp?.version} saved={settings} version={stamp?.version} /> : <Skeleton />}
    </Page>
  )
}

type Draft = CredentialSettings & { extensionsText: string }

const draftOf = (settings: CredentialSettings): Draft => ({
  ...settings,
  extensionsText: (settings.fileExtensions ?? []).join(' '),
})

function Form({ saved, version }: { saved: CredentialSettings; version: number | undefined }) {
  const { t } = useTranslation('credentials')
  const toast = useToast()
  const [base] = useState(() => draftOf(saved))
  const [draft, setDraft] = useState(base)
  const [errors, setErrors] = useState<Record<string, string>>({})
  const [saving, setSaving] = useState(false)

  const set = (patch: Partial<Draft>) => {
    setDraft((d) => ({ ...d, ...patch }))
    setErrors({})
  }

  const auth = (v: unknown) => t(`authTitle.${v as CredentialAuthMode}`)
  const days = (v: unknown) => t('settings.days', { count: Number(v) })
  const changes = collectChanges([
    diffField('cs-auth', t('settings.defaultAuth'), base.defaultAuth, draft.defaultAuth, auth),
    diffField(
      'cs-expiry',
      t('settings.defaultExpiry'),
      base.defaultExpiryDays,
      draft.defaultExpiryDays,
      days,
    ),
    diffField('cs-max-expiry', t('settings.maxExpiry'), base.maxExpiryDays, draft.maxExpiryDays, days),
    diffField(
      'cs-views',
      t('settings.views'),
      [base.defaultViews, base.maxViews],
      [draft.defaultViews, draft.maxViews],
      (v) => (v as number[]).join(' / '),
    ),
    diffField('cs-lock', t('settings.lock'), base.lockAfter, draft.lockAfter, (v) =>
      t('settings.lockOption', { count: Number(v) }),
    ),
    diffField('cs-code', t('settings.code'), base.codeMinutes, draft.codeMinutes, (v) =>
      t('settings.minutes', { count: Number(v) }),
    ),
    diffField('cs-reveal', t('settings.reveal'), base.revealSeconds, draft.revealSeconds, (v) =>
      t('settings.seconds', { count: Number(v) }),
    ),
    diffField('cs-retention', t('settings.retention'), base.retentionDays, draft.retentionDays, days),
    diffField('cs-size', t('settings.fileSize'), base.maxFileMb, draft.maxFileMb),
    diffField('cs-ext', t('settings.fileExtensions'), base.extensionsText, draft.extensionsText),
  ])

  const save = async (): Promise<boolean> => {
    setSaving(true)
    try {
      const { extensionsText, ...body } = draft
      await putApiCredentialsSettings(
        { ...body, fileExtensions: extensionsText.split(/[\s,;]+/).filter(Boolean) },
        { version },
      )
      await refreshCredentials()
      toast.show({ tone: 'success', title: t('settings.saved') })
      return true
    } catch (error) {
      if (error instanceof ApiError && error.code === 'STALE_VERSION') {
        toast.show({ tone: 'danger', title: t('settings.saveFailed'), text: t('settings.stale') })
      } else {
        if (error instanceof ApiError && error.errors?.length) {
          setErrors(
            Object.fromEntries(
              error.errors.map((e) => [e.field ?? '', e.errorMessage ?? t('settings.invalid')]),
            ),
          )
        }
        toast.show({ tone: 'danger', title: t('settings.saveFailed'), text: errorText(error) })
      }
      return false
    } finally {
      setSaving(false)
    }
  }

  const unsaved = useUnsavedChanges({
    changes,
    onSave: save,
    onDiscard: () => set(base),
    saving,
    saveLabel: t('settings.save'),
    discardLabel: t('settings.discard'),
  })

  const choice = (
    key:
      'defaultExpiryDays' | 'maxExpiryDays' | 'lockAfter' | 'codeMinutes' | 'revealSeconds' | 'retentionDays',
    values: number[],
    label: (n: number) => string,
    title: string,
  ) => (
    <>
      <Select
        aria-label={title}
        value={draft[key] ?? ''}
        onChange={(e) => set({ [key]: Number(e.target.value) })}
      >
        {values.map((value) => (
          <option key={value} value={value}>
            {label(value)}
          </option>
        ))}
      </Select>
      {errors[key] ? (
        <span className="ui-help ui-help--error" role="alert">
          {errors[key]}
        </span>
      ) : null}
    </>
  )

  const numberField = (key: 'defaultViews' | 'maxViews' | 'maxFileMb', label: string) => (
    <Field label={label} error={errors[key]}>
      {({ id, describedBy, invalid }) => (
        <Input
          id={id}
          aria-describedby={describedBy}
          invalid={invalid}
          type="number"
          min={1}
          value={draft[key] ?? ''}
          onChange={(e) => set({ [key]: e.target.value === '' ? undefined : Number(e.target.value) })}
        />
      )}
    </Field>
  )

  const dayLabel = (n: number) => t('settings.days', { count: n })

  return (
    <>
      <SettingsSection title={t('settings.defaults')}>
        <Setting
          id="cs-auth"
          dirty={unsaved.isDirty('cs-auth')}
          title={t('settings.defaultAuth')}
          desc={t('settings.defaultAuthDesc')}
        >
          <Select
            aria-label={t('settings.defaultAuth')}
            value={draft.defaultAuth}
            onChange={(e) => set({ defaultAuth: e.target.value as CredentialAuthMode })}
          >
            {(['Otp', 'Passcode', 'None'] as const).map((mode) => (
              <option key={mode} value={mode}>
                {t(`authTitle.${mode}`)}
              </option>
            ))}
          </Select>
        </Setting>
        <Setting
          id="cs-expiry"
          dirty={unsaved.isDirty('cs-expiry')}
          title={t('settings.defaultExpiry')}
          desc={t('settings.defaultExpiryDesc')}
        >
          {choice('defaultExpiryDays', [1, 3, 7, 14], dayLabel, t('settings.defaultExpiry'))}
        </Setting>
        <Setting
          id="cs-max-expiry"
          dirty={unsaved.isDirty('cs-max-expiry')}
          title={t('settings.maxExpiry')}
          desc={t('settings.maxExpiryDesc')}
        >
          {choice('maxExpiryDays', [7, 14, 30], dayLabel, t('settings.maxExpiry'))}
        </Setting>
        <Setting
          id="cs-views"
          dirty={unsaved.isDirty('cs-views')}
          title={t('settings.views')}
          desc={t('settings.viewsDesc')}
        >
          <div className="ui-row">
            {numberField('defaultViews', t('settings.viewsDefault'))}
            {numberField('maxViews', t('settings.viewsMax'))}
          </div>
        </Setting>
      </SettingsSection>

      <SettingsSection title={t('settings.protection')}>
        <Setting
          id="cs-lock"
          dirty={unsaved.isDirty('cs-lock')}
          title={t('settings.lock')}
          desc={t('settings.lockDesc')}
        >
          {choice('lockAfter', [3, 5, 10], (n) => t('settings.lockOption', { count: n }), t('settings.lock'))}
        </Setting>
        <Setting
          id="cs-code"
          dirty={unsaved.isDirty('cs-code')}
          title={t('settings.code')}
          desc={t('settings.codeDesc')}
        >
          {choice('codeMinutes', [5, 10, 15], (n) => t('settings.minutes', { count: n }), t('settings.code'))}
        </Setting>
        <Setting
          id="cs-reveal"
          dirty={unsaved.isDirty('cs-reveal')}
          title={t('settings.reveal')}
          desc={t('settings.revealDesc')}
        >
          {choice(
            'revealSeconds',
            [15, 30, 60],
            (n) => t('settings.seconds', { count: n }),
            t('settings.reveal'),
          )}
        </Setting>
      </SettingsSection>

      <SettingsSection title={t('settings.storage')}>
        <Setting
          id="cs-retention"
          dirty={unsaved.isDirty('cs-retention')}
          title={t('settings.retention')}
          desc={t('settings.retentionDesc')}
        >
          {choice('retentionDays', [30, 90, 180, 365], dayLabel, t('settings.retention'))}
        </Setting>
        <Setting
          id="cs-size"
          dirty={unsaved.isDirty('cs-size') || unsaved.isDirty('cs-ext')}
          title={t('settings.files')}
          desc={t('settings.filesDesc')}
        >
          {numberField('maxFileMb', t('settings.fileSize'))}
          <Field label={t('settings.fileExtensions')} error={errors.fileExtensions}>
            {({ id, describedBy, invalid }) => (
              <Input
                id={id}
                aria-describedby={describedBy}
                invalid={invalid}
                className="ui-mono"
                value={draft.extensionsText}
                onChange={(e) => set({ extensionsText: e.target.value })}
              />
            )}
          </Field>
        </Setting>
      </SettingsSection>

      {unsaved.bar}
    </>
  )
}
