import { useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { putApiSettingsCompany } from '@/shared/api/generated/endpoints/settings/settings'
import type { SettingsResponse } from '@/shared/api/generated/models'
import { UploadPreview } from '@/shared/ui/admin'
import { Button, Choice, Input, Select, Switch } from '@/shared/ui/controls'
import { Flag } from '@/shared/ui/Flag'
import { collectChanges, diffField, useUnsavedChanges } from '@/shared/ui/UnsavedBar'
import { useToast } from '@/shared/ui/feedback'
import { IconUpload } from '@/shared/ui/icons'
import { Setting, SettingsSection } from '@/shared/ui/layout'
import { ConflictHint, StaleAlert } from '@/shared/realtime/StaleAlert'
import { isStaleError, useRecordSync } from '@/shared/realtime/useRecordSync'
import {
  SettingsLoader,
  useSettingsCrumb,
  TIME_ZONES,
  useCanManageSettings,
  useSettingsSaver,
} from './settingsCommon'

const MAX_LOGO_BYTES = 250_000
const MIN_LOGO_SIZE = 128
const LANGUAGES = ['vi', 'en']

export function CompanySection() {
  useSettingsCrumb('company')
  return <SettingsLoader>{(all) => <CompanyForm all={all} />}</SettingsLoader>
}

function readAsDataUrl(file: File): Promise<string> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader()
    reader.onload = () => resolve(String(reader.result))
    reader.onerror = () => reject(new Error('read'))
    reader.readAsDataURL(file)
  })
}

function imageSize(url: string): Promise<{ width: number; height: number }> {
  return new Promise((resolve, reject) => {
    const image = new Image()
    image.onload = () => resolve({ width: image.naturalWidth, height: image.naturalHeight })
    image.onerror = () => reject(new Error('image'))
    image.src = url
  })
}

function CompanyForm({ all }: { all: SettingsResponse }) {
  const { t } = useTranslation('admin')
  const { t: tc } = useTranslation()
  const toast = useToast()
  const saver = useSettingsSaver()
  const canManage = useCanManageSettings()
  const initial = all.company ?? {}
  const [name, setName] = useState(initial.name ?? '')
  const [logo, setLogo] = useState<string | null>(initial.logo ?? null)
  const [defaultLanguage, setDefaultLanguage] = useState(initial.defaultLanguage ?? 'vi')
  const [enabled, setEnabled] = useState<string[]>(initial.enabledLanguages ?? ['vi', 'en'])
  const [timeZone, setTimeZone] = useState(initial.timeZone ?? 'Asia/Ho_Chi_Minh')
  const [saving, setSaving] = useState(false)
  const fileRef = useRef<HTMLInputElement>(null)
  const stamp = all.companyStamp
  const sync = useRecordSync({
    type: 'settings',
    id: 'company',
    server: {
      values: {
        name: initial.name ?? '',
        logo: initial.logo ?? null,
        defaultLanguage: initial.defaultLanguage ?? 'vi',
        enabled: initial.enabledLanguages ?? ['vi', 'en'],
        timeZone: initial.timeZone ?? 'Asia/Ho_Chi_Minh',
      },
      version: stamp?.version,
      by: stamp?.by,
      at: stamp?.at,
    },
    draft: { name, logo, defaultLanguage, enabled, timeZone },
    apply: (values) => {
      setName(values.name)
      setLogo(values.logo)
      setDefaultLanguage(values.defaultLanguage)
      setEnabled(values.enabled)
      setTimeZone(values.timeZone)
    },
    refetch: saver.refresh,
    saving,
  })
  const base = sync.base

  const usage = new Map((all.languages ?? []).map((item) => [item.code, item.users ?? 0]))
  const zones = TIME_ZONES.some((zone) => zone.value === timeZone)
    ? TIME_ZONES
    : [...TIME_ZONES, { value: timeZone, label: timeZone }]

  const savedEnabled = [...base.enabled].sort()
  const nowEnabled = [...new Set([...enabled, defaultLanguage])].sort()
  const codes = (value: unknown) => (value as string[]).map((code) => code.toUpperCase()).join(', ')
  const changes = collectChanges([
    diffField(
      'set-name',
      t('settings.company.name.title'),
      base.name,
      name.trim(),
      (v) => String(v) || tc('unsaved.empty'),
    ),
    diffField(
      'set-logo',
      t('settings.company.logo.title'),
      Boolean(base.logo),
      Boolean(logo) && logo !== base.logo ? 'new' : Boolean(logo),
      (v) => (v === 'new' ? tc('unsaved.changed') : v ? tc('unsaved.on') : tc('unsaved.empty')),
    ),
    diffField(
      'set-default-lang',
      t('settings.company.defaultLanguage.title'),
      base.defaultLanguage,
      defaultLanguage,
      (v) => String(v).toUpperCase(),
    ),
    diffField('set-langs', t('settings.company.enabledLanguages.title'), savedEnabled, nowEnabled, codes),
    diffField('set-zone', t('settings.company.timeZone.title'), base.timeZone, timeZone, (v) => String(v)),
  ])

  const pickLogo = async (file: File | undefined) => {
    if (!file) {
      return
    }
    if (!['image/png', 'image/svg+xml'].includes(file.type)) {
      toast.show({ tone: 'danger', title: t('settings.company.logoType') })
      return
    }
    if (file.size > MAX_LOGO_BYTES) {
      toast.show({ tone: 'danger', title: t('settings.company.logoSize') })
      return
    }
    try {
      const url = await readAsDataUrl(file)
      const size = await imageSize(url)
      if (size.width < MIN_LOGO_SIZE || size.height < MIN_LOGO_SIZE || size.width !== size.height) {
        toast.show({ tone: 'danger', title: t('settings.company.logoDimension') })
        return
      }
      setLogo(url)
    } catch {
      toast.show({ tone: 'danger', title: t('settings.company.logoType') })
    }
  }

  const toggleLanguage = (code: string, on: boolean) => {
    setEnabled((current) => (on ? [...new Set([...current, code])] : current.filter((item) => item !== code)))
  }

  const save = async () => {
    setSaving(true)
    try {
      await putApiSettingsCompany({
        name: name.trim(),
        logo,
        defaultLanguage,
        enabledLanguages: [...new Set([...enabled, defaultLanguage])],
        timeZone,
        version: sync.version,
      })
      await saver.refresh()
      sync.accept()
      saver.done()
      return true
    } catch (error) {
      if (isStaleError(error)) {
        await saver.refresh()
      } else {
        saver.fail(error)
      }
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
    saveDisabled: !name.trim() || !!sync.stale,
    meta: sync.stale ? `· ${t('realtime:stale.saveBlocked')}` : undefined,
    disabled: !canManage,
    saveLabel: t('settings.save.submit'),
    discardLabel: t('settings.save.discard'),
  })

  return (
    <>
      {sync.stale ? <StaleAlert stale={sync.stale} what="settings" onLoad={sync.load} /> : null}
      <SettingsSection title={t('settings.company.info')}>
        <Setting
          id="set-name"
          dirty={isDirty('set-name')}
          title={t('settings.company.name.title')}
          desc={t('settings.company.name.desc')}
        >
          <Input
            aria-label={t('settings.company.name.title')}
            value={name}
            maxLength={200}
            disabled={!canManage}
            onChange={(e) => setName(e.target.value)}
          />
          <ConflictHint conflict={sync.conflictFor('name')} />
        </Setting>
        <Setting
          id="set-logo"
          dirty={isDirty('set-logo')}
          title={t('settings.company.logo.title')}
          desc={t('settings.company.logo.desc')}
        >
          <div className="ui-upload">
            <UploadPreview filled>
              {logo ? <img src={logo} alt="" /> : (name.trim().charAt(0) || 'N').toUpperCase()}
            </UploadPreview>
            {canManage ? (
              <>
                <input
                  ref={fileRef}
                  type="file"
                  hidden
                  accept="image/png,image/svg+xml"
                  data-testid="logo-file"
                  onChange={(e) => {
                    void pickLogo(e.target.files?.[0])
                    e.target.value = ''
                  }}
                />
                <Button variant="secondary" onClick={() => fileRef.current?.click()}>
                  <IconUpload />
                  {t('settings.company.logo.upload')}
                </Button>
                <Button variant="ghost" onClick={() => setLogo(null)}>
                  {t('settings.company.logo.remove')}
                </Button>
              </>
            ) : null}
          </div>
          <ConflictHint conflict={sync.conflictFor('logo')} />
        </Setting>
      </SettingsSection>

      <SettingsSection title={t('settings.company.region')}>
        <Setting
          id="set-default-lang"
          dirty={isDirty('set-default-lang')}
          title={t('settings.company.defaultLanguage.title')}
          desc={t('settings.company.defaultLanguage.desc')}
        >
          <Select
            aria-label={t('settings.company.defaultLanguage.title')}
            value={defaultLanguage}
            disabled={!canManage}
            onChange={(e) => setDefaultLanguage(e.target.value)}
          >
            {LANGUAGES.map((code) => (
              <option key={code} value={code}>
                {t(`settings.company.languages.${code}`)}
              </option>
            ))}
          </Select>
          <ConflictHint conflict={sync.conflictFor('defaultLanguage')} />
        </Setting>
        <Setting
          id="set-langs"
          dirty={isDirty('set-langs')}
          title={t('settings.company.enabledLanguages.title')}
          desc={t('settings.company.enabledLanguages.desc')}
        >
          <div className="ui-stack ui-stack--sm">
            {LANGUAGES.map((code) => {
              const isDefault = code === defaultLanguage
              return (
                <Choice
                  key={code}
                  control={
                    <Switch
                      checked={isDefault || enabled.includes(code)}
                      disabled={isDefault || !canManage}
                      onChange={(e) => toggleLanguage(code, e.target.checked)}
                    />
                  }
                  title={
                    <>
                      <Flag language={code} />
                      {t(`settings.company.languages.${code}`)}
                    </>
                  }
                  desc={
                    isDefault
                      ? t('settings.company.enabledLanguages.default')
                      : t('settings.company.enabledLanguages.usage', { count: usage.get(code) ?? 0 })
                  }
                />
              )
            })}
          </div>
          <ConflictHint conflict={sync.conflictFor('enabled')} />
        </Setting>
        <Setting
          id="set-zone"
          dirty={isDirty('set-zone')}
          title={t('settings.company.timeZone.title')}
          desc={t('settings.company.timeZone.desc')}
        >
          <Select
            aria-label={t('settings.company.timeZone.title')}
            value={timeZone}
            disabled={!canManage}
            onChange={(e) => setTimeZone(e.target.value)}
          >
            {zones.map((zone) => (
              <option key={zone.value} value={zone.value}>
                {zone.label}
              </option>
            ))}
          </Select>
          <ConflictHint conflict={sync.conflictFor('timeZone')} />
        </Setting>
      </SettingsSection>

      {bar}
    </>
  )
}
