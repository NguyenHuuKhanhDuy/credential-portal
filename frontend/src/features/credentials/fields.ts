import type { TFunction } from 'i18next'
import type {
  CredentialFieldSpec,
  CredentialFieldType,
  CredentialNumberFormat,
  FieldInput,
} from '@/shared/api/generated/models'

export const MAX_FIELDS = 30

export const FIELD_TYPES: CredentialFieldType[] = [
  'Text',
  'Multiline',
  'Secret',
  'Number',
  'Email',
  'Url',
  'PublicKey',
  'PrivateKey',
  'File',
  'Choice',
  'Json',
]

export type DraftFile = { name: string; size: number; base64: string }

/** What has been given for one field. */
export type ValueState = { text: string; file: DraftFile | null; passphrase: string }

export const emptyValue: ValueState = { text: '', file: null, passphrase: '' }

/** A field while it is being edited: the spec, plus the value for share links. */
export type DraftField = {
  uid: string
  label: string
  key: string
  /** Once someone edits the key it no longer follows the label. */
  keyTouched: boolean
  type: CredentialFieldType
  required: boolean
  secret: boolean
  hint: string
  maxLength: string
  min: string
  max: string
  options: string
  extensions: string
  maxSizeMb: string
  numberFormat: CredentialNumberFormat
  decimalPlaces: string
  value: string
  file: DraftFile | null
  passphrase: string
}

let serial = 0
const nextUid = () => `f${Date.now().toString(36)}${++serial}`

export const isForcedSecret = (type: CredentialFieldType) => type === 'Secret' || type === 'PrivateKey'

export const isSecret = (field: Pick<DraftField, 'type' | 'secret'>) =>
  isForcedSecret(field.type) || (field.secret && field.type !== 'PublicKey')

export function emptyField(taken: string[] = []): DraftField {
  return {
    uid: nextUid(),
    label: '',
    key: uniqueKey('field', taken),
    keyTouched: false,
    type: 'Text',
    required: true,
    secret: false,
    hint: '',
    maxLength: '',
    min: '',
    max: '',
    options: '',
    extensions: '',
    maxSizeMb: '',
    numberFormat: 'Integer',
    decimalPlaces: '2',
    value: '',
    file: null,
    passphrase: '',
  }
}

export function fromSpec(spec: CredentialFieldSpec): DraftField {
  return {
    uid: nextUid(),
    label: spec.label ?? '',
    key: spec.key ?? '',
    keyTouched: true,
    type: spec.type ?? 'Text',
    required: spec.required ?? false,
    secret: spec.secret ?? false,
    hint: spec.hint ?? '',
    maxLength: spec.maxLength?.toString() ?? '',
    min: spec.min?.toString() ?? '',
    max: spec.max?.toString() ?? '',
    options: (spec.options ?? []).join('\n'),
    extensions: (spec.extensions ?? []).join(' '),
    maxSizeMb: spec.maxSizeMb?.toString() ?? '',
    numberFormat: spec.numberFormat ?? 'Integer',
    decimalPlaces: spec.decimalPlaces?.toString() ?? '2',
    value: '',
    file: null,
    passphrase: '',
  }
}

const number = (text: string) => (text.trim() === '' || Number.isNaN(Number(text)) ? null : Number(text))

export const optionList = (text: string) =>
  text
    .split('\n')
    .map((o) => o.trim())
    .filter(Boolean)

export function toSpec(field: DraftField): CredentialFieldSpec {
  const text = field.type === 'Text' || field.type === 'Multiline' || field.type === 'Secret'
  const extensions = field.extensions.split(/[\s,;]+/).filter(Boolean)
  return {
    label: field.label.trim(),
    key: field.key.trim(),
    type: field.type,
    required: field.required,
    secret: isSecret(field),
    hint: field.hint.trim() || null,
    maxLength: text ? number(field.maxLength) : null,
    min: field.type === 'Number' ? number(field.min) : null,
    max: field.type === 'Number' ? number(field.max) : null,
    options: field.type === 'Choice' ? optionList(field.options) : null,
    extensions: field.type === 'File' && extensions.length > 0 ? extensions : null,
    maxSizeMb: field.type === 'File' ? number(field.maxSizeMb) : null,
    numberFormat: field.type === 'Number' ? field.numberFormat : 'Integer',
    decimalPlaces:
      field.type === 'Number' && field.numberFormat === 'Decimal' ? number(field.decimalPlaces) : null,
  }
}

export function toInput(
  field: Pick<DraftField, 'key' | 'type' | 'value' | 'file' | 'passphrase'>,
): FieldInput {
  if (field.type === 'File') {
    return {
      key: field.key.trim(),
      fileName: field.file?.name ?? null,
      fileBase64: field.file?.base64 ?? null,
    }
  }
  if (field.type === 'Number') {
    // The page shows a decimal comma; what is sent and stored uses a dot.
    return { key: field.key.trim(), text: field.value.trim().replace(',', '.') }
  }
  if (field.type === 'PrivateKey' && field.passphrase) {
    return { key: field.key.trim(), text: field.value, passphrase: field.passphrase }
  }
  return { key: field.key.trim(), text: field.value }
}

export function keyFromLabel(label: string): string {
  const plain = label
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/[đĐ]/g, 'd')
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '_')
    .replace(/^[_0-9]+|_+$/g, '')
  return plain.slice(0, 40).replace(/_+$/, '')
}

export function uniqueKey(base: string, taken: string[]): string {
  const start = base || 'field'
  if (!taken.includes(start)) {
    return start
  }
  let n = 2
  while (taken.includes(`${start}_${n}`)) {
    n++
  }
  return `${start}_${n}`
}

export type FieldErrors = {
  label?: string
  key?: string
  options?: string
  value?: string
  /** Set when the problem with the value is its passphrase. */
  valueOn?: 'passphrase'
  other?: string
}

/** The problems that can be told before asking the server, keyed by the field's uid. */
export function checkFields(fields: DraftField[], t: TFunction): Record<string, FieldErrors> {
  const result: Record<string, FieldErrors> = {}
  const seen = new Map<string, DraftField>()
  for (const field of fields) {
    const errors: FieldErrors = {}
    if (!field.label.trim()) {
      errors.label = t('errors.required', { name: t('builder.label') })
    }
    const key = field.key.trim()
    const other = seen.get(key)
    if (!/^[a-z][a-z0-9_]{0,39}$/.test(key)) {
      errors.key = t('errors.keyFormat')
    } else if (other) {
      errors.key = t('errors.duplicateKey', { other: other.label || other.key })
    } else {
      seen.set(key, field)
    }
    if (field.type === 'Choice' && optionList(field.options).length === 0) {
      errors.options = t('errors.options')
    }
    if (Object.keys(errors).length > 0) {
      result[field.uid] = errors
    }
  }
  return result
}

/** Puts the server's answer ("fields.1.key", "values.api_key") on the rows it is about; the rest is returned. */
export function serverErrors(
  errors: { field?: string | null; errorMessage?: string | null }[],
  fields: DraftField[],
): { byField: Record<string, FieldErrors>; rest: { field: string; message: string }[] } {
  const byField: Record<string, FieldErrors> = {}
  const rest: { field: string; message: string }[] = []
  const put = (uid: string, key: keyof FieldErrors, message: string) => {
    byField[uid] = { ...byField[uid], [key]: message }
  }
  for (const error of errors) {
    const path = error.field ?? ''
    const message = error.errorMessage ?? ''
    const spec = /^fields\.(\d+)\.(\w+)$/.exec(path)
    const value = /^values\.(.+)$/.exec(path)
    const row = spec ? fields[Number(spec[1])] : fields.find((f) => f.key.trim() === value?.[1])
    if (!row) {
      rest.push({ field: path, message })
    } else if (value) {
      put(row.uid, 'value', message)
    } else {
      const name = spec![2]
      put(row.uid, name === 'label' || name === 'key' || name === 'options' ? name : 'other', message)
    }
  }
  return { byField, rest }
}
