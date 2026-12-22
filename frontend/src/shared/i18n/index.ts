import i18n from 'i18next'
import LanguageDetector from 'i18next-browser-languagedetector'
import { initReactI18next } from 'react-i18next'
import enCommon from './locales/en/common.json'
import enErrors from './locales/en/errors.json'
import viCommon from './locales/vi/common.json'
import viErrors from './locales/vi/errors.json'
import { adminEn, adminVi } from '@/features/admin/locales'
import { credentialsEn, credentialsVi } from '@/features/credentials/locales'
import { staffEn, staffVi } from '@/features/staff/locales'
import { authEn, authVi } from '@/features/auth/locales'
import { realtimeEn, realtimeVi } from '@/shared/realtime/locales'
import { dateRangeEn, dateRangeVi } from '@/shared/ui/dateRange/locales'

export const LANGUAGES = ['vi', 'en'] as const
export type Language = (typeof LANGUAGES)[number]
/** Each language is named in itself, so the menu stays readable whatever the current language is. */
export const LANGUAGE_NAMES: Record<Language, string> = { vi: 'Tiếng Việt', en: 'English' }

export const resources = {
  vi: {
    common: viCommon,
    errors: viErrors,
    auth: authVi,
    admin: adminVi,
    credentials: credentialsVi,
    staff: staffVi,
    realtime: realtimeVi,
    dateRange: dateRangeVi,
  },
  en: {
    common: enCommon,
    errors: enErrors,
    auth: authEn,
    admin: adminEn,
    credentials: credentialsEn,
    staff: staffEn,
    realtime: realtimeEn,
    dateRange: dateRangeEn,
  },
}

/** Registers extra namespaces (feature screens add their own files). */
export function addNamespace(ns: string, vi: object, en: object): void {
  i18n.addResourceBundle('vi', ns, vi, true, true)
  i18n.addResourceBundle('en', ns, en, true, true)
}

void i18n
  .use(LanguageDetector)
  .use(initReactI18next)
  .init({
    resources,
    fallbackLng: 'vi',
    supportedLngs: [...LANGUAGES],
    defaultNS: 'common',
    ns: ['common', 'errors', 'auth', 'admin', 'credentials', 'staff', 'realtime', 'dateRange'],
    interpolation: { escapeValue: false },
    detection: {
      order: ['localStorage', 'navigator'],
      lookupLocalStorage: 'portal.lang',
      caches: ['localStorage'],
    },
  })

function syncHtmlLang(lng: string) {
  document.documentElement.lang = lng.startsWith('en') ? 'en' : 'vi'
}
syncHtmlLang(i18n.language)
i18n.on('languageChanged', syncHtmlLang)

export function currentLanguage(): Language {
  return i18n.language.startsWith('en') ? 'en' : 'vi'
}

export function formatDate(value: Date | string | number, timeZone?: string): string {
  return new Intl.DateTimeFormat(currentLanguage() === 'vi' ? 'vi-VN' : 'en-GB', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    timeZone,
  }).format(new Date(value))
}

export function formatDateTime(value: Date | string | number, timeZone?: string): string {
  return new Intl.DateTimeFormat(currentLanguage() === 'vi' ? 'vi-VN' : 'en-GB', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    hour12: false,
    timeZone,
  })
    .format(new Date(value))
    .replace(',', '')
}

/** Resolves an API errorMessageCode to localized text, falling back to the server message. */
export function errorText(code: string | undefined | null, fallback?: string): string {
  if (code && i18n.exists(`errors:codes.${code}`)) {
    return i18n.t(`errors:codes.${code}`)
  }
  return fallback ?? i18n.t('errors:codes.UNKNOWN')
}

export default i18n

/** "2 phút trước" style text for recent timestamps, absolute date beyond a week. */
export function formatRelative(value: string | null | undefined, fallback = '—'): string {
  if (!value) {
    return fallback
  }
  const diffSeconds = Math.round((new Date(value).getTime() - Date.now()) / 1000)
  const abs = Math.abs(diffSeconds)
  const rtf = new Intl.RelativeTimeFormat(currentLanguage() === 'vi' ? 'vi' : 'en', { numeric: 'auto' })
  if (abs < 60) return rtf.format(Math.round(diffSeconds), 'second')
  if (abs < 3600) return rtf.format(Math.round(diffSeconds / 60), 'minute')
  if (abs < 86400) return rtf.format(Math.round(diffSeconds / 3600), 'hour')
  if (abs < 7 * 86400) return rtf.format(Math.round(diffSeconds / 86400), 'day')
  return formatDateTime(value).split(' ')[0] ?? fallback
}

/** "Hôm nay, 14:32" / "Hôm qua, 17:42" for the last two days, a full date and time before that. */
export function formatDayTime(value: string | null | undefined, timeZone?: string, fallback = '—'): string {
  if (!value) {
    return fallback
  }
  const locale = currentLanguage() === 'vi' ? 'vi-VN' : 'en-GB'
  const dayKey = (date: Date) => new Intl.DateTimeFormat('en-CA', { timeZone }).format(date)
  const at = new Date(value)
  const now = new Date()
  const time = new Intl.DateTimeFormat(locale, {
    hour: '2-digit',
    minute: '2-digit',
    hour12: false,
    timeZone,
  }).format(at)
  let offset: number | null = null
  if (dayKey(at) === dayKey(now)) {
    offset = 0
  } else if (dayKey(at) === dayKey(new Date(now.getTime() - 86400000))) {
    offset = -1
  }
  if (offset === null) {
    return formatDateTime(at, timeZone)
  }
  const word = new Intl.RelativeTimeFormat(locale, { numeric: 'auto' }).format(offset, 'day')
  return `${word.charAt(0).toUpperCase()}${word.slice(1)}, ${time}`
}
