import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { putApiSettingsMaintenance } from '@/shared/api/generated/endpoints/settings/settings'
import type { SettingsResponse } from '@/shared/api/generated/models'
import { formatMaintenanceWindow } from '@/shared/lib/maintenance'
import { isoToZonedText, zonedTextToIso } from '@/shared/lib/zonedTime'
import { Button, Select, Textarea } from '@/shared/ui/controls'
import { DateTimeRangePicker, type Schedule } from '@/shared/ui/dateRange'
import { EmptyState } from '@/shared/ui/feedback'
import { IconWrench } from '@/shared/ui/icons'
import { formatDay, makeDay, todayIn } from '@/shared/ui/dateRange/dates'
import { collectChanges, diffField, useUnsavedChanges } from '@/shared/ui/UnsavedBar'
import { MaintenanceBannerView } from '@/shared/ui/MaintenanceBanner'
import { Setting, SettingsSection } from '@/shared/ui/layout'
import { ConflictHint, StaleAlert } from '@/shared/realtime/StaleAlert'
import { isStaleError, useRecordSync } from '@/shared/realtime/useRecordSync'
import { SettingsLoader, useSettingsCrumb, useCanManageSettings, useSettingsSaver } from './settingsCommon'

const NOTICE = [24, 72]

/** "22:00 thứ Sáu, 19/12" in the company zone. */
function formatNoticeStart(date: Date, timeZone: string, language: string): string {
  const vi = language.startsWith('vi')
  const time = new Intl.DateTimeFormat(language, {
    timeZone,
    hour: '2-digit',
    minute: '2-digit',
    hour12: false,
  }).format(date)
  const weekday = new Intl.DateTimeFormat(language, { timeZone, weekday: vi ? 'long' : 'short' }).format(date)
  const dateParts = new Intl.DateTimeFormat(language, {
    timeZone,
    day: '2-digit',
    month: '2-digit',
  }).formatToParts(date)
  const dd = dateParts.find((part) => part.type === 'day')?.value ?? ''
  const mm = dateParts.find((part) => part.type === 'month')?.value ?? ''
  const day = vi ? `${dd}/${mm}` : `${mm}/${dd}`
  const name = vi ? weekday.charAt(0).toLowerCase() + weekday.slice(1) : weekday
  return `${time} ${name}, ${day}`
}

/** The form keeps each end as "20/12/2026 · 22:00" in the company zone; the picker wants day and time apart. */
function splitText(text: string) {
  const match = /^(\d{2})\/(\d{2})\/(\d{4}) · (\d{2}:\d{2})$/.exec(text)
  return match
    ? { day: makeDay(Number(match[3]), Number(match[2]), Number(match[1])), time: match[4]! }
    : null
}

function joinText(day: string, time: string): string {
  const [year, month, date] = day.split('-')
  return `${date}/${month}/${year} · ${time}`
}

export function MaintenanceSection() {
  useSettingsCrumb('maintenance')
  return <SettingsLoader>{(all) => <MaintenanceForm key={all.company?.timeZone} all={all} />}</SettingsLoader>
}

function MaintenanceForm({ all }: { all: SettingsResponse }) {
  const { t, i18n } = useTranslation('admin')
  const { t: tc } = useTranslation()
  const saver = useSettingsSaver()
  const canManage = useCanManageSettings()
  const initial = all.maintenance ?? {}
  const timeZone = all.company?.timeZone ?? 'Asia/Ho_Chi_Minh'
  const savedStart = initial.startsAt ? isoToZonedText(initial.startsAt, timeZone) : ''
  const savedEnd = initial.endsAt ? isoToZonedText(initial.endsAt, timeZone) : ''

  const [startText, setStartText] = useState(savedStart)
  const [endText, setEndText] = useState(savedEnd)
  const [message, setMessage] = useState(initial.message ?? '')
  const [notice, setNotice] = useState(initial.noticeHours ?? 24)
  const [emailOnNotice, setEmailOnNotice] = useState(initial.emailOnNotice ?? true)
  const [exempt, setExempt] = useState(initial.exemptSystemRoles ?? true)
  const [saving, setSaving] = useState(false)
  const stamp = all.maintenanceStamp
  const sync = useRecordSync({
    type: 'settings',
    id: 'maintenance',
    server: {
      values: {
        startText: savedStart,
        endText: savedEnd,
        message: initial.message ?? '',
        notice: initial.noticeHours ?? 24,
        emailOnNotice: initial.emailOnNotice ?? true,
        exempt: initial.exemptSystemRoles ?? true,
      },
      version: stamp?.version,
      by: stamp?.by,
      at: stamp?.at,
    },
    draft: { startText, endText, message, notice, emailOnNotice, exempt },
    apply: (values) => {
      setStartText(values.startText)
      setEndText(values.endText)
      setMessage(values.message)
      setNotice(values.notice)
      setEmailOnNotice(values.emailOnNotice)
      setExempt(values.exempt)
    },
    refetch: saver.refresh,
    saving,
  })
  const base = sync.base

  const empty = startText.trim() === '' && endText.trim() === ''
  const startIso = zonedTextToIso(startText, timeZone)
  const endIso = zonedTextToIso(endText, timeZone)
  const valid = empty || (!!startIso && !!endIso && endIso > startIso)

  const start = splitText(startText)
  const end = splitText(endText)
  const schedule: Schedule | null =
    start && end ? { startDay: start.day, startTime: start.time, endDay: end.day, endTime: end.time } : null
  const shownTime = (value: unknown) => {
    const parts = splitText(String(value))
    return parts ? `${formatDay(parts.day, i18n.language)} ${parts.time}` : tc('unsaved.empty')
  }

  const text = (value: unknown) => String(value) || tc('unsaved.empty')
  const changes = collectChanges([
    diffField('set-time', t('settings.maintenance.time.start'), base.startText, startText.trim(), shownTime),
    diffField('set-time', t('settings.maintenance.time.end'), base.endText, endText.trim(), shownTime),
    diffField('set-message', t('settings.maintenance.message.title'), base.message, message.trim(), text),
    diffField('set-notice', t('settings.maintenance.notice.title'), base.notice, notice, (v) => `${v}h`),
    diffField('set-notice', t('settings.maintenance.notice.email'), base.emailOnNotice, emailOnNotice, (v) =>
      v ? tc('unsaved.on') : tc('unsaved.off'),
    ),
    diffField('set-during', t('settings.maintenance.during.title'), base.exempt, exempt, (v) =>
      v ? tc('unsaved.on') : tc('unsaved.off'),
    ),
  ])
  const dirty = changes.length > 0
  const hasSaved = Boolean(initial.startsAt && initial.endsAt)

  const noticeFrom = startIso ? new Date(new Date(startIso).getTime() - notice * 3_600_000) : null
  const noticeText = noticeFrom ? formatNoticeStart(noticeFrom, timeZone, i18n.language) : ''
  const windowText =
    startIso && endIso && valid ? formatMaintenanceWindow(startIso, endIso, i18n.language) : null

  const persist = async (clear: boolean) => {
    setSaving(true)
    try {
      await putApiSettingsMaintenance({
        startsAt: clear ? null : startIso,
        endsAt: clear ? null : endIso,
        message: clear ? null : message.trim() || null,
        noticeHours: notice,
        emailOnNotice,
        exemptSystemRoles: exempt,
        version: sync.version,
      })
      await saver.refresh()
      sync.accept()
      saver.done(clear ? t('settings.maintenance.cancelled') : undefined)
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
    onSave: () => persist(false),
    onDiscard: sync.discard,
    saving,
    saveDisabled: !valid || !!sync.stale,
    disabled: !canManage,
    meta: sync.stale
      ? `· ${t('realtime:stale.saveBlocked')}`
      : noticeText
        ? `· ${t('settings.maintenance.audience', { count: all.activeUsers ?? 0, time: noticeText })}`
        : undefined,
    saveLabel: empty ? t('settings.save.submit') : t('settings.maintenance.submit'),
    discardLabel: t('settings.maintenance.discard'),
  })

  return (
    <>
      {sync.stale ? <StaleAlert stale={sync.stale} what="settings" onLoad={sync.load} /> : null}
      <SettingsSection title={t('settings.maintenance.schedule')}>
        <Setting
          id="set-time"
          dirty={isDirty('set-time')}
          title={t('settings.maintenance.time.title')}
          desc={t('settings.maintenance.time.desc')}
        >
          <div className="ui-pop ui-pop--block">
            <DateTimeRangePicker
              value={schedule}
              today={todayIn(timeZone)}
              timeZone={timeZone}
              disabled={!canManage}
              onApply={(next) => {
                setStartText(joinText(next.startDay, next.startTime))
                setEndText(joinText(next.endDay, next.endTime))
              }}
            />
          </div>
          <ConflictHint conflict={sync.conflictFor('startText') ?? sync.conflictFor('endText')} />
        </Setting>
        <Setting
          id="set-message"
          dirty={isDirty('set-message')}
          title={t('settings.maintenance.message.title')}
          desc={t('settings.maintenance.message.desc')}
        >
          <Textarea
            rows={2}
            aria-label={t('settings.maintenance.message.title')}
            placeholder={t('settings.maintenance.message.placeholder')}
            maxLength={300}
            value={message}
            disabled={!canManage}
            onChange={(e) => setMessage(e.target.value)}
          />
          <ConflictHint conflict={sync.conflictFor('message')} />
        </Setting>
        <Setting
          id="set-notice"
          dirty={isDirty('set-notice')}
          title={t('settings.maintenance.notice.title')}
          desc={t('settings.maintenance.notice.desc')}
        >
          <div className="ui-stack ui-stack--sm">
            <Select
              aria-label={t('settings.maintenance.notice.title')}
              value={notice}
              disabled={!canManage}
              onChange={(e) => setNotice(Number(e.target.value))}
            >
              {NOTICE.map((value) => (
                <option key={value} value={value}>
                  {t(`settings.maintenance.notice.options.${value}`)}
                </option>
              ))}
            </Select>
            <label className="ui-choice">
              <input
                type="checkbox"
                className="ui-check"
                checked={emailOnNotice}
                disabled={!canManage}
                onChange={(e) => setEmailOnNotice(e.target.checked)}
              />
              <span className="ui-label">{t('settings.maintenance.notice.email')}</span>
            </label>
          </div>
          <ConflictHint
            conflict={
              sync.conflictFor('notice') ?? (sync.conflictFor('emailOnNotice') ? { theirs: {} } : null)
            }
          />
        </Setting>
        <Setting
          id="set-during"
          dirty={isDirty('set-during')}
          title={t('settings.maintenance.during.title')}
          desc={t('settings.maintenance.during.desc')}
        >
          <label className="ui-choice">
            <input
              type="checkbox"
              className="ui-check"
              checked={exempt}
              disabled={!canManage}
              onChange={(e) => setExempt(e.target.checked)}
            />
            <span className="ui-label">{t('settings.maintenance.during.exempt')}</span>
          </label>
          <ConflictHint conflict={sync.conflictFor('exempt') ? { theirs: {} } : null} />
        </Setting>
      </SettingsSection>

      <section>
        <h2 className="ui-section-title">{t('settings.maintenance.preview')}</h2>
        {windowText ? (
          <div className="ui-stack ui-stack--sm">
            <div className="ui-card">
              <MaintenanceBannerView
                window={windowText}
                message={message.trim()}
                hideLabel={tc('maintenanceBanner.hide')}
                detail={
                  <a className="ui-link ui-spacer" href="#detail" onClick={(e) => e.preventDefault()}>
                    {tc('maintenanceBanner.detail')}
                  </a>
                }
              />
            </div>
            <p className="ui-meta">{t('settings.maintenance.previewMeta', { time: noticeText })}</p>
            {hasSaved && !dirty && canManage ? (
              <div>
                <Button variant="secondary" loading={saving} onClick={() => void persist(true)}>
                  {t('settings.maintenance.cancel')}
                </Button>
              </div>
            ) : null}
          </div>
        ) : (
          <div className="ui-card">
            <EmptyState
              icon={<IconWrench />}
              title={t('settings.maintenance.previewEmpty.title')}
              text={t('settings.maintenance.previewEmpty.text')}
            />
          </div>
        )}
      </section>

      {bar}
    </>
  )
}
