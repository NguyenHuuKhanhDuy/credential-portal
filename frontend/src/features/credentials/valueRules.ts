import type { TFunction } from 'i18next'
import type { CredentialFieldSpec, CredentialFieldType } from '@/shared/api/generated/models'
import type { ValueState } from './fields'
import { findJsonProblem } from './json'
import { keyInfoText, readKey } from './keys'

/** The rules of the value inputs. The server runs them again and decides; these only say it sooner. */

export type ValueError = { text: string; on?: 'passphrase' }

export type FileLimits = { maxFileMb: number; extensions: string[] }

export type Described = { info?: string; passphrase?: 'required' | 'optional' }

const LENGTHS: Partial<Record<CredentialFieldType, number>> = {
  Secret: 512,
  Multiline: 4000,
  PublicKey: 8000,
  PrivateKey: 16000,
  Json: 16000,
  Url: 2000,
}

export const maxLengthOf = (spec: CredentialFieldSpec) =>
  spec.maxLength ?? LENGTHS[spec.type ?? 'Text'] ?? 255

export const isDecimal = (spec: CredentialFieldSpec) =>
  spec.type === 'Number' && spec.numberFormat === 'Decimal'

const placesOf = (spec: CredentialFieldSpec) => spec.decimalPlaces ?? 2

/** "1.25" as the pages show it. */
export const withComma = (text: string) => text.replace('.', ',')

export const isPlainNumber = (text: string) => /^-?\d+([.,]\d+)?$/.test(text.trim())

/** A label in the middle of a sentence: "Username" reads "username", "API key" stays. */
export function nameInSentence(label: string): string {
  return /^\p{Lu}\p{Ll}/u.test(label) ? label.charAt(0).toLowerCase() + label.slice(1) : label
}

export function fileLimitsOf(spec: CredentialFieldSpec, limits: FileLimits) {
  const own = (spec.extensions ?? []).map((e) => e.trim().toLowerCase()).filter(Boolean)
  return {
    extensions: own.length > 0 ? own : limits.extensions,
    maxMb: Math.min(spec.maxSizeMb ?? limits.maxFileMb, limits.maxFileMb),
  }
}

type Range = 'between' | 'from' | 'upTo' | 'any'

function rangeOf(spec: CredentialFieldSpec) {
  const shown = (n: number) => withComma(String(n))
  const min = spec.min
  const max = spec.max
  const has = (n: number | null | undefined): n is number => n !== null && n !== undefined
  const range: Range = has(min) && has(max) ? 'between' : has(min) ? 'from' : has(max) ? 'upTo' : 'any'
  return { range, values: { min: has(min) ? shown(min) : '', max: has(max) ? shown(max) : '' } }
}

/** "Số nguyên từ 1 đến 65535." — the line under a number input. */
export function numberRule(spec: CredentialFieldSpec, t: TFunction): string {
  const { range, values } = rangeOf(spec)
  const kind = isDecimal(spec) ? 'decimal' : 'integer'
  return t(`value.rule.${kind}.${range}`, { ...values, places: placesOf(spec) })
}

export function numberProblem(spec: CredentialFieldSpec, text: string, t: TFunction): string | undefined {
  const trimmed = text.trim()
  const { range, values } = rangeOf(spec)
  const kind = isDecimal(spec) ? 'decimal' : 'integer'
  const wrong = () => t(`value.wrong.${kind}.${range}`, values)
  const match = /^-?\d+(?:[.,](\d+))?$/.exec(trimmed)
  if (!match || (kind === 'integer' && match[1] !== undefined)) {
    return wrong()
  }
  if (kind === 'decimal' && (match[1]?.length ?? 0) > placesOf(spec)) {
    return t('value.tooManyDecimals', { places: placesOf(spec) })
  }
  const value = Number(trimmed.replace(',', '.'))
  const outside =
    (spec.min !== null && spec.min !== undefined && value < spec.min) ||
    (spec.max !== null && spec.max !== undefined && value > spec.max)
  return outside ? wrong() : undefined
}

export function fileProblem(
  spec: CredentialFieldSpec,
  file: { name: string; size: number },
  limits: FileLimits,
  t: TFunction,
): string | undefined {
  const { extensions, maxMb } = fileLimitsOf(spec, limits)
  const dot = file.name.lastIndexOf('.')
  const extension = dot < 0 ? '' : file.name.slice(dot).toLowerCase()
  if (!extensions.includes(extension)) {
    return t('value.fileType', {
      extension: extension || file.name,
      allowed: extensions.join(', '),
    })
  }
  if (file.size > maxMb * 1024 * 1024) {
    return t('value.fileSize', { max: maxMb })
  }
  return file.size === 0 ? t('value.fileEmpty') : undefined
}

/** What the green line says about a value that reads well, and whether a key asks for its passphrase. */
export async function describeValue(
  spec: CredentialFieldSpec,
  text: string,
  t: TFunction,
): Promise<Described> {
  const trimmed = text.trim()
  if (!trimmed) {
    return {}
  }
  if (spec.type === 'Json') {
    if (findJsonProblem(trimmed)) {
      return {}
    }
    const parsed: unknown = JSON.parse(trimmed)
    if (Array.isArray(parsed)) {
      return { info: t('value.jsonItems', { count: parsed.length }) }
    }
    if (parsed && typeof parsed === 'object') {
      return { info: t('value.jsonKeys', { count: Object.keys(parsed).length }) }
    }
    return { info: t('value.jsonOk') }
  }
  const key = await readKey(trimmed)
  if (!key) {
    return {}
  }
  if (spec.type === 'PublicKey') {
    return key.kind === 'public' ? { info: t('value.readKey', { info: keyInfoText(key) }) } : {}
  }
  if (key.kind === 'public') {
    return {}
  }
  if (key.kind === 'certificate' || key.encrypted === null) {
    return {
      info: t('value.readKey', { info: key.info }),
      passphrase: key.encrypted === null ? 'optional' : undefined,
    }
  }
  return {
    info: t('value.readKey', {
      info: `${key.info} · ${t(key.encrypted ? 'value.encrypted' : 'value.notEncrypted')}`,
    }),
    passphrase: key.encrypted ? 'required' : undefined,
  }
}

/** The problem with what was given for one field, if any. `name` is how messages call the field. */
export async function checkValue(
  spec: CredentialFieldSpec,
  value: ValueState,
  limits: FileLimits,
  name: string,
  t: TFunction,
): Promise<ValueError | undefined> {
  const type = spec.type ?? 'Text'
  const fail = (text: string): ValueError => ({ text })
  if (type === 'File') {
    if (!value.file) {
      return spec.required ? fail(t('value.chooseFile')) : undefined
    }
    const problem = fileProblem(spec, value.file, limits, t)
    return problem ? fail(problem) : undefined
  }

  // Secrets are kept exactly as typed; everything else loses surrounding spaces.
  const text = type === 'Secret' ? value.text : value.text.trim()
  if (!value.text.trim()) {
    if (!spec.required) {
      return undefined
    }
    return fail(t(type === 'Choice' ? 'value.choose' : 'value.required', { name: nameInSentence(name) }))
  }
  if (text.length > maxLengthOf(spec)) {
    return fail(t('value.tooLong', { max: maxLengthOf(spec), now: text.length }))
  }

  switch (type) {
    case 'Number': {
      const problem = numberProblem(spec, text, t)
      return problem ? fail(problem) : undefined
    }
    case 'Email':
      return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(text) ? undefined : fail(t('value.email'))
    case 'Url':
      if (!/^https:\/\//i.test(text)) {
        return fail(t('value.https'))
      }
      return URL.canParse(text) ? undefined : fail(t('value.url'))
    case 'Choice':
      return (spec.options ?? []).includes(text)
        ? undefined
        : fail(t('value.choose', { name: nameInSentence(name) }))
    case 'Json': {
      const problem = findJsonProblem(text)
      return problem
        ? fail(
            t('value.json', {
              line: problem.line,
              column: problem.column,
              reason: t(`value.jsonReason.${problem.reason}`),
            }),
          )
        : undefined
    }
    case 'PublicKey': {
      const key = await readKey(text)
      if (!key) {
        return fail(t('value.publicKey'))
      }
      return key.kind === 'public' ? undefined : fail(t('value.wantsPublic'))
    }
    case 'PrivateKey': {
      const key = await readKey(text)
      if (!key) {
        return fail(t('value.privateKey'))
      }
      if (key.kind === 'public') {
        return fail(t('value.wantsPrivate'))
      }
      return key.encrypted && !value.passphrase
        ? { text: t('value.passphraseRequired'), on: 'passphrase' }
        : undefined
    }
    default:
      return undefined
  }
}
