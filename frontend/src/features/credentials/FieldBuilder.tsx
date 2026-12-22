import { useId, useState, type DragEvent } from 'react'
import { useTranslation } from 'react-i18next'
import type {
  CredentialFieldType,
  CredentialNumberFormat,
  CredentialSettings,
} from '@/shared/api/generated/models'
import { Badge, Button, Field, Input, Switch, Textarea } from '@/shared/ui/controls'
import { useToast } from '@/shared/ui/feedback'
import {
  IconChevronDown,
  IconChevronUp,
  IconCopy,
  IconEdit,
  IconGrip,
  IconMore,
  IconPlus,
  IconTrash,
} from '@/shared/ui/icons'
import { ListSelect } from '@/shared/ui/listbox'
import { Menu, MenuItem, MenuSeparator } from '@/shared/ui/overlays'
import { moveRadio } from './RadioCards'
import {
  emptyField,
  FIELD_TYPES,
  isForcedSecret,
  isSecret,
  keyFromLabel,
  MAX_FIELDS,
  toSpec,
  uniqueKey,
  type DraftField,
  type FieldErrors,
} from './fields'
import { ValueField } from './ValueField'
import { numberRule, type ValueError } from './valueRules'

type Props = {
  fields: DraftField[]
  onChange: (fields: DraftField[]) => void
  /** Share links ask for the value of every field. */
  withValues?: boolean
  errors: Record<string, FieldErrors>
  openId: string | null
  onOpenId: (uid: string | null) => void
  settings: CredentialSettings | undefined
  onInsert?: () => void
  showHint?: boolean
  onValueError?: (uid: string, error: ValueError | undefined) => void
}

export function FieldBuilder({
  fields,
  onChange,
  withValues,
  errors,
  openId,
  onOpenId,
  settings,
  onInsert,
  showHint,
  onValueError,
}: Props) {
  const { t } = useTranslation('credentials')
  const toast = useToast()
  const [dragging, setDragging] = useState<string | null>(null)
  const [armed, setArmed] = useState<string | null>(null)

  const patch = (uid: string, change: Partial<DraftField>) =>
    onChange(fields.map((f) => (f.uid === uid ? { ...f, ...change } : f)))

  const takenBy = (uid: string) => fields.filter((f) => f.uid !== uid).map((f) => f.key)

  const move = (from: number, to: number) => {
    if (to < 0 || to >= fields.length || from === to) {
      return
    }
    const next = [...fields]
    const [item] = next.splice(from, 1)
    next.splice(to, 0, item!)
    onChange(next)
  }

  const add = () => {
    const field = emptyField(fields.map((f) => f.key))
    onChange([...fields, field])
    onOpenId(field.uid)
  }

  const duplicate = (field: DraftField, index: number) => {
    const copy = {
      ...field,
      uid: emptyField().uid,
      key: uniqueKey(
        field.key,
        fields.map((f) => f.key),
      ),
      keyTouched: true,
    }
    const next = [...fields]
    next.splice(index + 1, 0, copy)
    onChange(next)
    onOpenId(copy.uid)
  }

  const remove = (field: DraftField) => {
    const before = fields
    onChange(fields.filter((f) => f.uid !== field.uid))
    toast.show({
      tone: 'info',
      title: t('builder.removed', { name: field.label || t('builder.unnamed') }),
      actionLabel: t('builder.undo'),
      onAction: () => onChange(before),
    })
  }

  const dragOver = (event: DragEvent, index: number) => {
    if (!dragging) {
      return
    }
    event.preventDefault()
    const from = fields.findIndex((f) => f.uid === dragging)
    if (from >= 0 && from !== index) {
      move(from, index)
    }
  }

  return (
    <div className="ui-stack">
      {fields.length > 0 ? (
        <div className="ui-fields">
          {fields.map((field, index) => {
            const open = openId === field.uid
            const error = errors[field.uid]
            const name = field.label || t('builder.unnamed')
            const showEdit = open || withValues || !!error
            return (
              <div
                key={field.uid}
                className={[
                  'ui-fieldrow',
                  open && 'is-open',
                  error && 'is-error',
                  dragging === field.uid && 'is-dragging',
                ]
                  .filter(Boolean)
                  .join(' ')}
                draggable={armed === field.uid}
                onDragStart={(event) => {
                  event.dataTransfer.effectAllowed = 'move'
                  event.dataTransfer.setData('text/plain', field.uid)
                  setDragging(field.uid)
                }}
                onDragEnd={() => {
                  setDragging(null)
                  setArmed(null)
                }}
                onDragOver={(event) => dragOver(event, index)}
                onDrop={(event) => event.preventDefault()}
              >
                <span
                  className="ui-fieldrow__handle"
                  aria-hidden="true"
                  onPointerDown={() => setArmed(field.uid)}
                  onPointerUp={() => setArmed(null)}
                >
                  <IconGrip />
                </span>
                <div className="ui-fieldrow__main">
                  <span className="ui-fieldrow__name">
                    {name}
                    {field.required ? <span className="ui-label__req">*</span> : null}
                  </span>
                  <span className="ui-fieldrow__key">{field.key}</span>
                </div>
                <div className="ui-fieldrow__meta">
                  <Badge>{t(`types.${field.type}`)}</Badge>
                  {isSecret(field) ? (
                    <Badge tone="outline" small>
                      {t('builder.keyVault')}
                    </Badge>
                  ) : null}
                </div>
                <Menu
                  wide
                  label={t('builder.menu', { name })}
                  trigger={
                    <Button variant="ghost" size="sm" icon aria-label={t('builder.rowActions', { name })}>
                      <IconMore />
                    </Button>
                  }
                >
                  <MenuItem icon={<IconEdit />} onSelect={() => onOpenId(field.uid)}>
                    {t('builder.edit')}
                  </MenuItem>
                  <MenuItem
                    icon={<IconChevronUp />}
                    disabled={index === 0}
                    onSelect={() => move(index, index - 1)}
                  >
                    {t('builder.up')}
                  </MenuItem>
                  <MenuItem
                    icon={<IconChevronDown />}
                    disabled={index === fields.length - 1}
                    onSelect={() => move(index, index + 1)}
                  >
                    {t('builder.down')}
                  </MenuItem>
                  <MenuItem
                    icon={<IconCopy />}
                    disabled={fields.length >= MAX_FIELDS}
                    onSelect={() => duplicate(field, index)}
                  >
                    {t('builder.duplicate')}
                  </MenuItem>
                  <MenuSeparator />
                  <MenuItem danger icon={<IconTrash />} onSelect={() => remove(field)}>
                    {t('builder.remove')}
                  </MenuItem>
                </Menu>
                {showEdit ? (
                  <div className="ui-fieldrow__edit">
                    <Config
                      field={field}
                      error={error}
                      full={open}
                      settings={settings}
                      onChange={(change) => patch(field.uid, change)}
                      taken={takenBy(field.uid)}
                    />
                    {withValues ? (
                      <ValueField
                        className="ui-fieldrow__wide"
                        label={t('builder.value')}
                        spec={toSpec(field)}
                        value={{ text: field.value, file: field.file, passphrase: field.passphrase }}
                        error={error?.value ? { text: error.value, on: error.valueOn } : undefined}
                        limits={{
                          maxFileMb: settings?.maxFileMb ?? 10,
                          extensions: settings?.fileExtensions ?? [],
                        }}
                        onChange={(next) =>
                          patch(field.uid, {
                            value: next.text,
                            file: next.file,
                            passphrase: next.passphrase,
                          })
                        }
                        onError={(problem) => onValueError?.(field.uid, problem)}
                      />
                    ) : null}
                    {open ? (
                      <div className="ui-fieldrow__wide ui-toolbar">
                        <Button variant="ghost" size="sm" onClick={() => remove(field)}>
                          <IconTrash />
                          {t('builder.remove')}
                        </Button>
                        <Button
                          variant="secondary"
                          size="sm"
                          className="ui-spacer"
                          onClick={() => onOpenId(null)}
                        >
                          {t('builder.done')}
                        </Button>
                      </div>
                    ) : null}
                  </div>
                ) : null}
              </div>
            )
          })}
        </div>
      ) : null}
      <div className="ui-toolbar">
        <Button variant="secondary" size="sm" onClick={add} disabled={fields.length >= MAX_FIELDS}>
          <IconPlus />
          {withValues ? t('builder.addValue') : t('builder.add')}
        </Button>
        {onInsert ? (
          <Button variant="ghost" size="sm" onClick={onInsert}>
            <IconCopy />
            {t('builder.insert')}
          </Button>
        ) : null}
        {showHint ? (
          <span className="ui-meta ui-spacer">{t('builder.reorderHint', { max: MAX_FIELDS })}</span>
        ) : null}
      </div>
    </div>
  )
}

/** The settings of one field. Closed rows show only the inputs that have a problem. */
function Config({
  field,
  error,
  full,
  settings,
  onChange,
  taken,
}: {
  field: DraftField
  error: FieldErrors | undefined
  full: boolean
  settings: CredentialSettings | undefined
  onChange: (change: Partial<DraftField>) => void
  taken: string[]
}) {
  const { t } = useTranslation('credentials')
  const mb = settings?.maxFileMb ?? 10
  const textual = field.type === 'Text' || field.type === 'Multiline' || field.type === 'Secret'

  const label =
    full || error?.label ? (
      <Field label={t('builder.label')} required error={error?.label}>
        {({ id, describedBy, invalid }) => (
          <Input
            id={id}
            aria-describedby={describedBy}
            invalid={invalid}
            value={field.label}
            autoFocus={full && !field.label}
            onChange={(e) =>
              onChange({
                label: e.target.value,
                ...(field.keyTouched ? {} : { key: uniqueKey(keyFromLabel(e.target.value), taken) }),
              })
            }
          />
        )}
      </Field>
    ) : null

  const key =
    full || error?.key ? (
      <Field
        label={t('builder.key')}
        required
        error={error?.key}
        help={full ? t('builder.keyHelp') : undefined}
      >
        {({ id, describedBy, invalid }) => (
          <Input
            id={id}
            aria-describedby={describedBy}
            invalid={invalid}
            className="ui-mono"
            value={field.key}
            onChange={(e) => onChange({ key: e.target.value, keyTouched: true })}
          />
        )}
      </Field>
    ) : null

  const options =
    (full && field.type === 'Choice') || error?.options ? (
      <Field
        className="ui-fieldrow__wide"
        label={t('builder.options')}
        required
        help={t('builder.optionsHelp')}
        error={error?.options}
      >
        {({ id, describedBy, invalid }) => (
          <Textarea
            id={id}
            aria-describedby={describedBy}
            invalid={invalid}
            rows={3}
            value={field.options}
            onChange={(e) => onChange({ options: e.target.value })}
          />
        )}
      </Field>
    ) : null

  const other = error?.other ? (
    <span className="ui-help ui-help--error ui-fieldrow__wide" role="alert">
      {error.other}
    </span>
  ) : null

  if (!full) {
    return (
      <>
        {label}
        {key}
        {options}
        {other}
      </>
    )
  }

  return (
    <>
      {label}
      {key}
      <div className="ui-field">
        <span className="ui-label" id={`${field.uid}-type`}>
          {t('builder.type')}
          <span className="ui-label__req">*</span>
        </span>
        <ListSelect
          wide
          labelledBy={`${field.uid}-type`}
          value={field.type}
          onChange={(value) =>
            onChange({ type: value as CredentialFieldType, value: '', file: null, passphrase: '' })
          }
          options={FIELD_TYPES.map((type) => ({
            value: type,
            title: t(`types.${type}`),
            sub: type === 'Email' ? undefined : t(`typeSubs.${type}`, { mb }),
          }))}
        />
      </div>
      {textual ? (
        <Field label={t('builder.maxLength')}>
          {({ id }) => (
            <Input
              id={id}
              type="number"
              min={1}
              placeholder={field.type === 'Secret' ? '512' : field.type === 'Text' ? '255' : '4000'}
              value={field.maxLength}
              onChange={(e) => onChange({ maxLength: e.target.value })}
            />
          )}
        </Field>
      ) : null}
      {field.type === 'PublicKey' ? (
        <Field label={t('builder.keyFormat')} help={t('builder.keyFormatHelp')}>
          {({ id }) => <Input id={id} readOnly value={t('builder.keyFormatValue')} />}
        </Field>
      ) : null}
      {field.type === 'Number' ? <NumberSettings field={field} onChange={onChange} /> : null}
      {field.type === 'File' ? (
        <>
          <Field label={t('builder.extensions')}>
            {({ id }) => (
              <Input
                id={id}
                className="ui-mono"
                placeholder={(settings?.fileExtensions ?? []).join(' ')}
                value={field.extensions}
                onChange={(e) => onChange({ extensions: e.target.value })}
              />
            )}
          </Field>
          <Field label={t('builder.maxSize')}>
            {({ id }) => (
              <Input
                id={id}
                type="number"
                min={1}
                max={mb}
                placeholder={String(mb)}
                value={field.maxSizeMb}
                onChange={(e) => onChange({ maxSizeMb: e.target.value })}
              />
            )}
          </Field>
        </>
      ) : null}
      {options}
      <Field className="ui-fieldrow__wide" label={t('builder.hint')}>
        {({ id }) => (
          <Input id={id} value={field.hint} onChange={(e) => onChange({ hint: e.target.value })} />
        )}
      </Field>
      <div className="ui-fieldrow__wide ui-row">
        <label className="ui-choice">
          <Switch checked={field.required} onChange={(e) => onChange({ required: e.target.checked })} />
          <span className="ui-label">{t('builder.required')}</span>
        </label>
        <label className="ui-choice">
          <Switch
            checked={isSecret(field)}
            disabled={isForcedSecret(field.type) || field.type === 'PublicKey'}
            onChange={(e) => onChange({ secret: e.target.checked })}
          />
          <span className="ui-label">{t('builder.secret')}</span>
        </label>
        {isForcedSecret(field.type) ? (
          <span className="ui-help">{t('builder.secretForced', { type: t(`types.${field.type}`) })}</span>
        ) : field.type === 'PublicKey' ? (
          <span className="ui-help">{t('builder.secretPublic')}</span>
        ) : null}
      </div>
      {other}
    </>
  )
}

/** Format, range and, for decimals, the digits allowed after the separator. */
function NumberSettings({
  field,
  onChange,
}: {
  field: DraftField
  onChange: (change: Partial<DraftField>) => void
}) {
  const { t } = useTranslation('credentials')
  const formatId = useId()
  const decimal = field.numberFormat === 'Decimal'
  const formats: CredentialNumberFormat[] = ['Integer', 'Decimal']
  return (
    <>
      <div className="ui-field ui-fieldrow__wide">
        <span className="ui-label" id={formatId}>
          {t('builder.numberFormat')}
        </span>
        <div
          className="ui-seg ui-seg--block"
          role="radiogroup"
          aria-labelledby={formatId}
          onKeyDown={moveRadio}
        >
          {formats.map((format) => (
            <button
              key={format}
              type="button"
              className="ui-seg__item"
              role="radio"
              aria-checked={field.numberFormat === format}
              tabIndex={field.numberFormat === format ? 0 : -1}
              onClick={() => onChange({ numberFormat: format, value: '' })}
            >
              {t(`builder.formats.${format}`)}
            </button>
          ))}
        </div>
        <span className="ui-help">{t(`builder.formatHelp.${field.numberFormat}`)}</span>
      </div>
      <Field label={t('builder.min')}>
        {({ id }) => (
          <Input
            id={id}
            type="number"
            value={field.min}
            onChange={(e) => onChange({ min: e.target.value })}
          />
        )}
      </Field>
      <Field label={t('builder.max')} help={decimal ? undefined : t('builder.openRange')}>
        {({ id, describedBy }) => (
          <Input
            id={id}
            aria-describedby={describedBy}
            type="number"
            value={field.max}
            onChange={(e) => onChange({ max: e.target.value })}
          />
        )}
      </Field>
      {decimal ? (
        <>
          <Field label={t('builder.decimalPlaces')} required help={t('builder.decimalPlacesHelp')}>
            {({ id, describedBy }) => (
              <Input
                id={id}
                aria-describedby={describedBy}
                type="number"
                min={0}
                max={6}
                value={field.decimalPlaces}
                onChange={(e) => onChange({ decimalPlaces: e.target.value })}
              />
            )}
          </Field>
          <div className="ui-field">
            <span className="ui-label">{t('builder.partnerSees')}</span>
            <span className="ui-help">
              {t('builder.partnerSeesText', { text: numberRule(toSpec(field), t) })}
            </span>
          </div>
        </>
      ) : null}
    </>
  )
}
