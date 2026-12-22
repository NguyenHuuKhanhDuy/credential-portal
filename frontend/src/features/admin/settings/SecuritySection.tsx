import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { putApiSettingsSecurity } from '@/shared/api/generated/endpoints/settings/settings'
import type { SettingsResponse } from '@/shared/api/generated/models'
import { Checkbox, Select, Switch } from '@/shared/ui/controls'
import { Table, TableWrap, Th } from '@/shared/ui/data'
import { collectChanges, diffField, useUnsavedChanges } from '@/shared/ui/UnsavedBar'
import { Setting, SettingsSection } from '@/shared/ui/layout'
import { ConflictHint, StaleAlert } from '@/shared/realtime/StaleAlert'
import { isStaleError, useRecordSync } from '@/shared/realtime/useRecordSync'
import { SettingsLoader, useSettingsCrumb, useCanManageSettings, useSettingsSaver } from './settingsCommon'

const LENGTHS = [8, 12]
const IDLE = [30, 120, 480]

export function SecuritySection() {
  useSettingsCrumb('security')
  return <SettingsLoader>{(all) => <SecurityForm all={all} />}</SettingsLoader>
}

function SecurityForm({ all }: { all: SettingsResponse }) {
  const { t } = useTranslation('admin')
  const { t: tc } = useTranslation()
  const saver = useSettingsSaver()
  const canManage = useCanManageSettings()
  const initial = all.security ?? {}
  const roles = all.roles ?? []
  const savedRoles = roles.filter((role) => role.required).map((role) => role.roleId ?? '')

  const [minLength, setMinLength] = useState(initial.passwordMinLength ?? 12)
  const [mixed, setMixed] = useState(initial.requireMixedCase ?? true)
  const [reuse, setReuse] = useState(initial.blockReuse ?? true)
  const [leaked, setLeaked] = useState(initial.blockLeaked ?? true)
  const [idle, setIdle] = useState(initial.idleSignOutMinutes ?? 120)
  const [required, setRequired] = useState<string[]>(savedRoles)
  const [saving, setSaving] = useState(false)
  const stamp = all.securityStamp
  const sync = useRecordSync({
    type: 'settings',
    id: 'security',
    server: {
      values: {
        minLength: initial.passwordMinLength ?? 12,
        mixed: initial.requireMixedCase ?? true,
        reuse: initial.blockReuse ?? true,
        leaked: initial.blockLeaked ?? true,
        idle: initial.idleSignOutMinutes ?? 120,
        required: savedRoles,
      },
      version: stamp?.version,
      by: stamp?.by,
      at: stamp?.at,
    },
    draft: { minLength, mixed, reuse, leaked, idle, required },
    apply: (values) => {
      setMinLength(values.minLength)
      setMixed(values.mixed)
      setReuse(values.reuse)
      setLeaked(values.leaked)
      setIdle(values.idle)
      setRequired(values.required)
    },
    refetch: saver.refresh,
    saving,
  })
  const base = sync.base
  const idleLabel = (minutes: number) => t(`settings.security.idle.options.${minutes}`)

  const onOff = (value: unknown) => (value ? tc('unsaved.on') : tc('unsaved.off'))
  const roleChanges = roles.map((role) =>
    diffField(
      'set-2fa',
      `${t('settings.security.twoFactor.title')} · ${role.name}`,
      base.required.includes(role.roleId ?? ''),
      required.includes(role.roleId ?? ''),
      onOff,
    ),
  )
  const changes = collectChanges([
    diffField('set-length', t('settings.security.length.title'), base.minLength, minLength, (value) =>
      t('settings.security.length.option', { count: Number(value) }),
    ),
    diffField('set-rules', t('settings.security.rules.mixed'), base.mixed, mixed, onOff),
    diffField('set-rules', t('settings.security.rules.reuse'), base.reuse, reuse, onOff),
    diffField('set-rules', t('settings.security.rules.leaked'), base.leaked, leaked, onOff),
    ...roleChanges,
    diffField('set-idle', t('settings.security.idle.title'), base.idle, idle, (value) =>
      idleLabel(Number(value)),
    ),
  ])

  const save = async () => {
    setSaving(true)
    try {
      await putApiSettingsSecurity({
        passwordMinLength: minLength,
        requireMixedCase: mixed,
        blockReuse: reuse,
        blockLeaked: leaked,
        idleSignOutMinutes: idle,
        twoFactorRoleIds: required,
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

  const toggleRole = (id: string, on: boolean) => {
    setRequired((current) => (on ? [...new Set([...current, id])] : current.filter((item) => item !== id)))
  }

  const { isDirty, bar } = useUnsavedChanges({
    changes,
    onSave: save,
    onDiscard: sync.discard,
    saving,
    saveDisabled: !!sync.stale,
    disabled: !canManage,
    meta: sync.stale ? `· ${t('realtime:stale.saveBlocked')}` : t('settings.security.appliesToAll'),
    saveLabel: t('settings.save.submit'),
    discardLabel: t('settings.save.discard'),
  })

  return (
    <>
      {sync.stale ? <StaleAlert stale={sync.stale} what="settings" onLoad={sync.load} /> : null}
      <SettingsSection title={t('settings.security.password')}>
        <Setting
          id="set-length"
          dirty={isDirty('set-length')}
          title={t('settings.security.length.title')}
          desc={t('settings.security.length.desc')}
        >
          <Select
            aria-label={t('settings.security.length.title')}
            value={minLength}
            disabled={!canManage}
            onChange={(e) => setMinLength(Number(e.target.value))}
          >
            {LENGTHS.map((value) => (
              <option key={value} value={value}>
                {t('settings.security.length.option', { count: value })}
              </option>
            ))}
          </Select>
          <ConflictHint conflict={sync.conflictFor('minLength')} />
        </Setting>
        <Setting
          id="set-rules"
          dirty={isDirty('set-rules')}
          title={t('settings.security.rules.title')}
          desc={t('settings.security.rules.desc')}
        >
          <div className="ui-stack ui-stack--sm">
            <label className="ui-choice">
              <Checkbox checked={mixed} disabled={!canManage} onChange={(e) => setMixed(e.target.checked)} />
              <span className="ui-label">{t('settings.security.rules.mixed')}</span>
            </label>
            <label className="ui-choice">
              <Checkbox checked={reuse} disabled={!canManage} onChange={(e) => setReuse(e.target.checked)} />
              <span className="ui-label">{t('settings.security.rules.reuse')}</span>
            </label>
            <label className="ui-choice">
              <Checkbox
                checked={leaked}
                disabled={!canManage}
                onChange={(e) => setLeaked(e.target.checked)}
              />
              <span className="ui-label">{t('settings.security.rules.leaked')}</span>
            </label>
          </div>
          <ConflictHint
            conflict={
              (sync.conflictFor('mixed') ?? sync.conflictFor('reuse') ?? sync.conflictFor('leaked'))
                ? { theirs: {} }
                : null
            }
          />
        </Setting>
      </SettingsSection>

      <SettingsSection title={t('settings.security.signIn')}>
        <Setting
          id="set-2fa"
          dirty={isDirty('set-2fa')}
          title={t('settings.security.twoFactor.title')}
          desc={t('settings.security.twoFactor.desc', { days: initial.twoFactorGraceDays ?? 7 })}
        >
          <TableWrap>
            <Table compact>
              <thead>
                <tr>
                  <Th width={70}>{t('settings.security.twoFactor.role')}</Th>
                  <Th width={30}>{t('settings.security.twoFactor.required')}</Th>
                </tr>
              </thead>
              <tbody>
                {roles.map((role) => (
                  <tr key={role.roleId}>
                    <th scope="row">{role.name}</th>
                    <td>
                      <Switch
                        aria-label={t('settings.security.twoFactor.for', { name: role.name })}
                        checked={role.locked ? true : required.includes(role.roleId ?? '')}
                        disabled={role.locked || !canManage}
                        onChange={(e) => toggleRole(role.roleId ?? '', e.target.checked)}
                      />
                    </td>
                  </tr>
                ))}
              </tbody>
            </Table>
          </TableWrap>
        </Setting>
        <Setting
          id="set-idle"
          dirty={isDirty('set-idle')}
          title={t('settings.security.idle.title')}
          desc={t('settings.security.idle.desc')}
        >
          <Select
            aria-label={t('settings.security.idle.label')}
            value={idle}
            disabled={!canManage}
            onChange={(e) => setIdle(Number(e.target.value))}
          >
            {IDLE.map((value) => (
              <option key={value} value={value}>
                {idleLabel(value)}
              </option>
            ))}
          </Select>
        </Setting>
        <Setting title={t('settings.security.lockout.title')} desc={t('settings.security.lockout.desc')}>
          <Select aria-label={t('settings.security.lockout.label')} defaultValue="5">
            <option value="5">{t('settings.security.lockout.option')}</option>
          </Select>
        </Setting>
      </SettingsSection>

      {bar}
    </>
  )
}
