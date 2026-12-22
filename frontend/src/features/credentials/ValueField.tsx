import { useEffect, useId, useRef, useState, type DragEvent, type FocusEvent } from 'react'
import { useTranslation } from 'react-i18next'
import type { CredentialFieldSpec } from '@/shared/api/generated/models'
import { cn } from '@/shared/lib/cn'
import { Button, Input, Textarea } from '@/shared/ui/controls'
import { IconCheckCircle, IconEye, IconEyeOff, IconFile, IconUpload, IconX } from '@/shared/ui/icons'
import { ListSelect } from '@/shared/ui/listbox'
import { fileSizeText } from './common'
import type { ValueState } from './fields'
import {
  checkValue,
  describeValue,
  fileLimitsOf,
  fileProblem,
  isDecimal,
  isPlainNumber,
  maxLengthOf,
  nameInSentence,
  numberProblem,
  numberRule,
  withComma,
  type Described,
  type FileLimits,
  type ValueError,
} from './valueRules'

type Props = {
  spec: CredentialFieldSpec
  value: ValueState
  error: ValueError | undefined
  onChange: (value: ValueState) => void
  /** Called on blur and after a paste; typing clears the error. */
  onError: (error: ValueError | undefined) => void
  limits: FileLimits
  /** Set when the input is not named after the field, as in the builder ("Giá trị"). */
  label?: string
  className?: string
}

/**
 * The input of one field, drawn as the kit "Ô nhập theo kiểu dữ liệu" shows it. The partner form and the value
 * of a share link both use it.
 */
export function ValueField({ spec, value, error, onChange, onError, limits, label, className }: Props) {
  const { t } = useTranslation('credentials')
  const id = useId()
  const labelId = `${id}-label`
  const helpId = `${id}-help`
  const [shown, setShown] = useState(false)
  const [described, setDescribed] = useState<Described & { of: string }>()
  const pasted = useRef(false)
  /** Grows with every change, so a check that finishes late is dropped. */
  const version = useRef(0)

  const type = spec.type ?? 'Text'
  const caption = label ?? spec.label ?? ''
  const name = spec.label || caption
  const keyed = type === 'PublicKey' || type === 'PrivateKey'
  const readable = keyed || type === 'Json'
  const invalid = !!error && error.on !== 'passphrase'
  const read = described?.of === value.text ? described : undefined

  const change = (next: ValueState) => {
    version.current++
    onError(undefined)
    onChange(next)
  }
  const set = (text: string) => change({ ...value, text })

  /** The passphrase has its own box, so its problem is only told once that box has had a turn. */
  const validate = async (next: ValueState, passphraseToo = false) => {
    const mine = version.current
    const problem = await checkValue(spec, next, limits, name, t)
    if (mine === version.current) {
      onError(problem?.on === 'passphrase' && !passphraseToo ? undefined : problem)
    }
  }

  const latest = useRef({ spec, value, validate })
  useEffect(() => {
    latest.current = { spec, value, validate }
  })

  // Keys and JSON are read a moment after the last change; a paste also reports what is wrong with it.
  useEffect(() => {
    if (!readable) {
      return undefined
    }
    let live = true
    const timer = window.setTimeout(() => {
      const current = latest.current
      void describeValue(current.spec, value.text, t).then((result) => {
        if (!live) {
          return
        }
        setDescribed({ ...result, of: value.text })
        if (pasted.current) {
          pasted.current = false
          void current.validate(current.value)
        }
      })
    }, 300)
    return () => {
      live = false
      window.clearTimeout(timer)
    }
  }, [readable, value.text, t])

  /** Moving to the eye button of the same input is not leaving it. */
  const leaving = (event: FocusEvent<HTMLElement>) =>
    !event.currentTarget.parentElement?.contains(event.relatedTarget)

  const constraint = () => {
    if (type === 'Number') {
      return numberRule(spec, t)
    }
    if (keyed) {
      return t('value.pasteWhole')
    }
    return (type === 'Text' || type === 'Secret') && spec.maxLength
      ? t('value.maxLength', { max: spec.maxLength })
      : ''
  }
  const help = [spec.hint, constraint()].filter(Boolean).join(' ')
  const ok = !error && read?.info
  const describedBy = invalid || ok || help ? helpId : undefined

  const line = invalid ? (
    <span id={helpId} className="ui-help ui-help--error" role="alert">
      {error.text}
    </span>
  ) : ok ? (
    <span id={helpId} className="ui-help ui-help--ok" role="status">
      <IconCheckCircle />
      {read.info}
    </span>
  ) : help ? (
    <span id={helpId} className="ui-help">
      {help}
    </span>
  ) : null

  const labelNode = (
    <label className="ui-label" id={labelId} htmlFor={id}>
      {caption}
      {spec.required ? (
        <span className="ui-label__req" aria-hidden="true">
          *
        </span>
      ) : null}
    </label>
  )

  const common = {
    id,
    invalid,
    'aria-describedby': describedBy,
    'aria-required': spec.required || undefined,
    value: value.text,
    onBlur: (event: FocusEvent<HTMLElement>) => {
      if (leaving(event)) {
        void validate(value)
      }
    },
  }

  const control = () => {
    if (type === 'Choice') {
      return (
        <ListSelect
          id={id}
          labelledBy={labelId}
          value={value.text}
          placeholder={t('value.choosePlaceholder', { name: nameInSentence(name) })}
          invalid={invalid}
          describedBy={describedBy}
          onChange={set}
          onBlur={() => void validate(value)}
          options={(spec.options ?? []).map((option) => ({ value: option, title: option }))}
        />
      )
    }
    if (type === 'File') {
      return (
        <FilePicker
          id={id}
          spec={spec}
          value={value}
          limits={limits}
          invalid={invalid}
          describedBy={describedBy}
          onPick={(file, problem) => {
            change({ ...value, file })
            if (problem) {
              onError({ text: problem })
            }
          }}
        />
      )
    }
    if (type === 'Multiline' || readable) {
      return (
        <Textarea
          {...common}
          className={readable ? 'ui-mono' : undefined}
          rows={3}
          spellCheck={false}
          placeholder={
            type === 'PublicKey'
              ? '-----BEGIN PUBLIC KEY-----'
              : type === 'PrivateKey'
                ? '-----BEGIN OPENSSH PRIVATE KEY-----'
                : type === 'Json'
                  ? '{ }'
                  : undefined
          }
          onPaste={() => {
            pasted.current = readable
          }}
          onChange={(e) => set(e.target.value)}
        />
      )
    }

    const decimal = isDecimal(spec)
    const inputType =
      type === 'Number'
        ? decimal
          ? 'text'
          : 'number'
        : type === 'Email'
          ? 'email'
          : type === 'Url'
            ? 'url'
            : 'text'
    const input = (
      <Input
        {...common}
        className={spec.secret ? 'has-action' : undefined}
        type={spec.secret && !shown ? 'password' : inputType}
        inputMode={type === 'Number' ? (decimal ? 'decimal' : 'numeric') : undefined}
        autoComplete="off"
        spellCheck={false}
        placeholder={
          type === 'Email'
            ? t('value.emailPlaceholder')
            : type === 'Url'
              ? 'https://'
              : decimal
                ? withComma((0).toFixed(spec.decimalPlaces ?? 2))
                : type === 'Secret'
                  ? t('value.pastePlaceholder', { name: nameInSentence(name) })
                  : type === 'Text'
                    ? t('value.enterPlaceholder', { name: nameInSentence(name) })
                    : undefined
        }
        // The wheel must not change a number that has focus.
        onWheel={inputType === 'number' ? (e) => e.currentTarget.blur() : undefined}
        onChange={(e) => set(e.target.value)}
        onBlur={(event) => {
          if (!leaving(event)) {
            return
          }
          // A number input holding something that is not a number reports an empty value.
          if (event.currentTarget.validity.badInput) {
            onError({ text: numberProblem(spec, '?', t)! })
            return
          }
          let next = value
          if (decimal && value.text.includes('.') && isPlainNumber(value.text)) {
            next = { ...value, text: withComma(value.text.trim()) }
            onChange(next)
          }
          void validate(next)
        }}
      />
    )
    if (!spec.secret) {
      return input
    }
    return (
      <span className="ui-input-wrap">
        {input}
        <Button
          variant="ghost"
          size="sm"
          icon
          className="ui-input-wrap__action"
          aria-label={t(shown ? 'public.hide' : 'public.show', { name: caption })}
          aria-pressed={shown}
          onClick={() => setShown((v) => !v)}
        >
          {shown ? <IconEyeOff /> : <IconEye />}
        </Button>
      </span>
    )
  }

  const askPassphrase =
    type === 'PrivateKey' && (!!read?.passphrase || !!value.passphrase || error?.on === 'passphrase')

  return (
    <>
      <div className={cn('ui-field', className)}>
        {type === 'Multiline' ? (
          <div className="ui-field__top">
            {labelNode}
            <span className="ui-field__count">
              {value.text.length}/{maxLengthOf(spec)}
            </span>
          </div>
        ) : (
          labelNode
        )}
        {control()}
        {line}
      </div>
      {askPassphrase ? (
        <Passphrase
          className={className}
          required={read?.passphrase !== 'optional'}
          value={value.passphrase}
          error={error?.on === 'passphrase' ? error.text : undefined}
          onChange={(passphrase) => change({ ...value, passphrase })}
          onLeave={() => void validate(value, true)}
        />
      ) : null}
    </>
  )
}

function Passphrase({
  value,
  error,
  required,
  onChange,
  onLeave,
  className,
}: {
  value: string
  error: string | undefined
  required: boolean
  onChange: (value: string) => void
  onLeave: () => void
  className: string | undefined
}) {
  const { t } = useTranslation('credentials')
  const id = useId()
  const [shown, setShown] = useState(false)
  const label = t('value.passphrase')
  return (
    <div className={cn('ui-field', className)}>
      <label className="ui-label" htmlFor={id}>
        {label}
        {required ? (
          <span className="ui-label__req" aria-hidden="true">
            *
          </span>
        ) : null}
      </label>
      <span className="ui-input-wrap">
        <Input
          id={id}
          className="has-action"
          type={shown ? 'text' : 'password'}
          autoComplete="off"
          spellCheck={false}
          invalid={!!error}
          aria-describedby={error ? `${id}-error` : undefined}
          value={value}
          onChange={(e) => onChange(e.target.value)}
          onBlur={(event) => {
            if (!event.currentTarget.parentElement?.contains(event.relatedTarget)) {
              onLeave()
            }
          }}
        />
        <Button
          variant="ghost"
          size="sm"
          icon
          className="ui-input-wrap__action"
          aria-label={t(shown ? 'public.hide' : 'public.show', { name: label })}
          aria-pressed={shown}
          onClick={() => setShown((v) => !v)}
        >
          {shown ? <IconEyeOff /> : <IconEye />}
        </Button>
      </span>
      {error ? (
        <span id={`${id}-error`} className="ui-help ui-help--error" role="alert">
          {error}
        </span>
      ) : null}
    </div>
  )
}

/** `.ui-file`: click or drop. The browser's own file input stays invisible inside it. */
function FilePicker({
  id,
  spec,
  value,
  limits,
  invalid,
  describedBy,
  onPick,
}: {
  id: string
  spec: CredentialFieldSpec
  value: ValueState
  limits: FileLimits
  invalid: boolean
  describedBy: string | undefined
  onPick: (file: ValueState['file'], problem?: string) => void
}) {
  const { t } = useTranslation('credentials')
  const input = useRef<HTMLInputElement>(null)
  const [over, setOver] = useState(false)
  const { extensions, maxMb } = fileLimitsOf(spec, limits)
  const file = value.file

  const choose = (chosen: File | undefined) => {
    if (!chosen) {
      return
    }
    const { name, size } = chosen
    const problem = fileProblem(spec, chosen, limits, t)
    if (problem) {
      // Kept by name so the message has something to point at; the content is not read.
      onPick({ name, size, base64: '' }, problem)
      return
    }
    const reader = new FileReader()
    reader.onload = () => {
      const data = String(reader.result)
      onPick({ name, size, base64: data.slice(data.indexOf(',') + 1) })
    }
    reader.readAsDataURL(chosen)
  }

  const drop = {
    onDragOver: (event: DragEvent) => {
      event.preventDefault()
      setOver(true)
    },
    onDragLeave: () => setOver(false),
    onDrop: (event: DragEvent) => {
      event.preventDefault()
      setOver(false)
      choose(event.dataTransfer.files[0])
    },
  }

  const native = (
    <input
      ref={input}
      id={id}
      type="file"
      className={file ? 'ui-sr-only' : undefined}
      tabIndex={file ? -1 : undefined}
      accept={extensions.join(',')}
      aria-invalid={(!file && invalid) || undefined}
      aria-describedby={describedBy}
      onChange={(e) => {
        choose(e.target.files?.[0])
        // The same file can be picked again after it is removed.
        e.target.value = ''
      }}
    />
  )

  if (!file) {
    return (
      <label className={cn('ui-file', over && 'is-dragover', invalid && 'is-error')} htmlFor={id} {...drop}>
        <IconUpload />
        <span className="ui-file__text">
          <span>{t('value.dropFile')}</span>
          <span className="ui-file__meta">
            {t('value.fileMeta', { allowed: extensions.join(', '), max: maxMb })}
          </span>
        </span>
        {native}
      </label>
    )
  }

  return (
    <>
      <div
        className={cn('ui-file is-filled', over && 'is-dragover')}
        aria-invalid={invalid || undefined}
        aria-describedby={describedBy}
        {...drop}
      >
        <IconFile />
        <span className="ui-file__text">
          <span className="ui-file__name">{file.name}</span>
          <span className="ui-file__meta">
            {invalid ? fileSizeText(file.size) : t('value.checked', { size: fileSizeText(file.size) })}
          </span>
        </span>
        <Button variant="ghost" size="sm" onClick={() => input.current?.click()}>
          {t('value.changeFile')}
        </Button>
        <Button
          variant="ghost"
          size="sm"
          icon
          aria-label={t('value.removeFile', { name: file.name })}
          onClick={() => onPick(null)}
        >
          <IconX />
        </Button>
      </div>
      {native}
    </>
  )
}
