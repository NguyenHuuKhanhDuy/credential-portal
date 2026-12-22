import { useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import { putMePreferences } from '@/shared/api/generated/endpoints/me/me'
import type { PreferencesDto } from '@/shared/api/generated/models'
import { reloadMe, useAuth } from '@/shared/auth/authStore'
import i18n, { currentLanguage, errorText, type Language } from '@/shared/i18n'
import { Segmented, Select } from '@/shared/ui/controls'
import { Option, ThemeOptionCard } from '@/shared/ui/domain'
import { useToast } from '@/shared/ui/feedback'
import { Flag } from '@/shared/ui/Flag'
import { Setting, SettingsSection } from '@/shared/ui/layout'
import { useTheme, type Density, type ThemeMode } from '@/shared/theme/ThemeProvider'
import { SectionHead } from './SectionHead'

const ZONES = [
  'Asia/Ho_Chi_Minh',
  'Asia/Bangkok',
  'Asia/Singapore',
  'Asia/Tokyo',
  'UTC',
  'Europe/London',
  'America/New_York',
]
const FORMATS = ['locale', 'dmy', 'mdy', 'ymd'] as const

function zoneLabel(zone: string): string {
  const offset =
    new Intl.DateTimeFormat('en', { timeZone: zone, timeZoneName: 'longOffset' })
      .formatToParts(new Date())
      .find((p) => p.type === 'timeZoneName')?.value ?? ''
  const city =
    zone === 'Asia/Ho_Chi_Minh' && currentLanguage() === 'vi'
      ? 'Hà Nội, TP.HCM'
      : (zone.split('/').pop() ?? zone).replace(/_/g, ' ')
  return `(${offset.replace('GMT', 'UTC') || 'UTC'}) ${city}`
}

function previewText(format: string, zone: string): string {
  const lang = currentLanguage() === 'vi' ? 'vi-VN' : 'en-US'
  const now = new Date()
  const parts = new Intl.DateTimeFormat('en-GB', {
    timeZone: zone,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).formatToParts(now)
  const get = (type: string) => parts.find((p) => p.type === type)?.value ?? ''
  const date =
    format === 'dmy'
      ? `${get('day')}/${get('month')}/${get('year')}`
      : format === 'mdy'
        ? `${get('month')}/${get('day')}/${get('year')}`
        : format === 'ymd'
          ? `${get('year')}-${get('month')}-${get('day')}`
          : new Intl.DateTimeFormat(lang, { timeZone: zone, dateStyle: 'full' }).format(now)
  const time = new Intl.DateTimeFormat(lang, {
    timeZone: zone,
    hour: '2-digit',
    minute: '2-digit',
    hour12: false,
  }).format(now)
  const money = new Intl.NumberFormat(lang, {
    style: 'currency',
    currency: lang === 'vi-VN' ? 'VND' : 'USD',
  }).format(1250000)
  return `${date} · ${time} · ${money}`
}

export function AppearanceSection() {
  const { t } = useTranslation('staff')
  const { me } = useAuth()
  const toast = useToast()
  const { mode, density, setMode, setDensity } = useTheme()
  const prefs: PreferencesDto = me?.preferences ?? {}
  const zone = prefs.timeZone ?? 'Asia/Ho_Chi_Minh'
  const format = prefs.dateFormat ?? 'locale'

  const savePrefs = async (patch: Partial<PreferencesDto>) => {
    try {
      await putMePreferences({
        language: currentLanguage(),
        theme: mode,
        density,
        timeZone: zone,
        dateFormat: format,
        ...patch,
      })
      await reloadMe()
      toast.show({ tone: 'success', title: t('saved') })
    } catch (e) {
      toast.show({
        tone: 'danger',
        title: t('saveFailed'),
        text: e instanceof ApiError ? errorText(e.code, e.message) : undefined,
      })
    }
  }

  return (
    <>
      <SectionHead section="appearance" />
      <SettingsSection>
        <Setting title={t('appearance.theme')} desc={t('appearance.themeDesc')}>
          <div className="ui-setting__control ui-grid ui-grid--3">
            {(['light', 'dark', 'system'] as ThemeMode[]).map((variant) => (
              <ThemeOptionCard
                key={variant}
                variant={variant}
                label={t(`appearance.${variant}`)}
                pressed={mode === variant}
                onClick={() => {
                  setMode(variant)
                  void savePrefs({ theme: variant })
                }}
              />
            ))}
          </div>
        </Setting>
        <Setting title={t('appearance.density')} desc={t('appearance.densityDesc')}>
          <Segmented<Density>
            label={t('appearance.densityLabel')}
            value={density}
            onChange={(value) => {
              setDensity(value)
              void savePrefs({ density: value })
            }}
            items={[
              { value: 'comfortable', label: t('appearance.comfortable') },
              { value: 'compact', label: t('appearance.compact') },
            ]}
          />
        </Setting>
        <Setting title={t('region.language')} desc={t('region.languageDesc')}>
          <div className="ui-grid ui-grid--2">
            {(['vi', 'en'] as Language[]).map((lng) => (
              <Option
                key={lng}
                icon={<Flag language={lng} large />}
                title={lng === 'vi' ? 'Tiếng Việt' : 'English'}
                sub={lng === 'vi' ? t('region.viSub') : t('region.enSub')}
                pressed={currentLanguage() === lng}
                onClick={() => {
                  void i18n.changeLanguage(lng)
                  void savePrefs({ language: lng })
                }}
              />
            ))}
          </div>
        </Setting>
        <Setting title={t('region.zone')} desc={t('region.zoneDesc')}>
          <div className="ui-stack">
            <div className="ui-grid ui-grid--2">
              <div className="ui-field">
                <label className="ui-label" htmlFor="pref-zone">
                  {t('region.timeZone')}
                </label>
                <Select
                  id="pref-zone"
                  size_="lg"
                  value={zone}
                  onChange={(e) => void savePrefs({ timeZone: e.target.value })}
                >
                  {ZONES.map((z) => (
                    <option key={z} value={z}>
                      {zoneLabel(z)}
                    </option>
                  ))}
                </Select>
              </div>
              <div className="ui-field">
                <label className="ui-label" htmlFor="pref-format">
                  {t('region.dateFormat')}
                </label>
                <Select
                  id="pref-format"
                  size_="lg"
                  value={format}
                  onChange={(e) => void savePrefs({ dateFormat: e.target.value })}
                >
                  {FORMATS.map((f) => (
                    <option key={f} value={f}>
                      {t(`region.formats.${f}`)}
                    </option>
                  ))}
                </Select>
              </div>
            </div>
            <div className="ui-preview-line">
              {t('region.preview')} <strong>{previewText(format, zone)}</strong>
            </div>
          </div>
        </Setting>
      </SettingsSection>
    </>
  )
}
