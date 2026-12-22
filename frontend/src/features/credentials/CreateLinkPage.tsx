import { useNavigate, useSearch } from '@tanstack/react-router'
import { useId, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useDetailCrumb } from '@/app/detailCrumb'
import { ApiError } from '@/shared/api/errors'
import { useGetApiCredentialsRequestsId } from '@/shared/api/generated/endpoints/credential-requests/credential-requests'
import { useGetApiCredentialsTemplates } from '@/shared/api/generated/endpoints/credential-setup/credential-setup'
import { useGetApiCredentialsSharesId } from '@/shared/api/generated/endpoints/credential-shares/credential-shares'
import type {
  CredentialAuthMode,
  CredentialFieldSpec,
  CredentialSettings,
  LinkDetail,
} from '@/shared/api/generated/models'
import { hasPermission, useAuth } from '@/shared/auth/authStore'
import { Button, Checkbox, Field, Input, Skeleton, Textarea } from '@/shared/ui/controls'
import { Alert, useToast } from '@/shared/ui/feedback'
import { IconExternal, IconLock } from '@/shared/ui/icons'
import { Card, Page } from '@/shared/ui/layout'
import { Dialog } from '@/shared/ui/overlays'
import { linkApi } from './api'
import { BackHead } from './BackHead'
import { errorText, refreshCredentials, type Kind } from './common'
import { CreatedDialog, type Created } from './CreatedDialog'
import { ExpiryPicker, expiryInstant, presetForDays, type Expiry } from './ExpiryPicker'
import { FieldBuilder } from './FieldBuilder'
import {
  checkFields,
  emptyField,
  fromSpec,
  MAX_FIELDS,
  serverErrors,
  toInput,
  toSpec,
  uniqueKey,
  type DraftField,
  type FieldErrors,
} from './fields'
import { useCredentialOptions, DEFAULT_TIME_ZONE } from './options'
import { PublicFields, type PublicValues } from './public/PublicFields'
import { checkValue, type FileLimits, type ValueError } from './valueRules'
import { moveRadio } from './RadioCards'
import { SettingsColumn } from './SettingsColumn'
import { TemplatePicker } from './TemplatePicker'

export function CreateRequestPage() {
  return <Loader kind="requests" key="requests" />
}

export function CreateSharePage() {
  return <Loader kind="shares" key="shares" />
}

type Start = {
  title: string
  message: string
  recipientName: string
  recipientEmail: string
  authMode: CredentialAuthMode | null
  specs: CredentialFieldSpec[]
  templateId: string | null
}

/** Waits for what the form starts from: the settings, and the template or link it copies. */
function Loader({ kind }: { kind: Kind }) {
  const { from, template } = useSearch({ strict: false }) as { from?: string; template?: string }
  const { settings, timeZone } = useCredentialOptions()
  const request = useGetApiCredentialsRequestsId(from ?? '', {
    query: { enabled: !!from && kind === 'requests' },
  })
  const share = useGetApiCredentialsSharesId(from ?? '', { query: { enabled: !!from && kind === 'shares' } })
  const templates = useGetApiCredentialsTemplates({ query: { enabled: !!template } })
  const source = kind === 'requests' ? request : share
  const waiting = !settings || (!!from && source.isPending) || (!!template && templates.isPending)

  if (waiting) {
    return (
      <Page>
        <Skeleton />
      </Page>
    )
  }

  const link: LinkDetail | undefined = source.data?.data.data
  const chosen = templates.data?.data.data?.find((x) => x.id === template)
  return (
    <CreateForm
      key={`${from ?? ''}:${template ?? ''}`}
      kind={kind}
      settings={settings}
      timeZone={timeZone || DEFAULT_TIME_ZONE}
      start={{
        title: link?.title ?? '',
        message: link?.message ?? '',
        recipientName: link?.recipientName ?? '',
        recipientEmail: link?.recipientEmail ?? '',
        authMode: link?.authMode ?? null,
        specs: (link ? link.fields?.map((f) => f.spec!) : chosen?.fields) ?? [],
        templateId: chosen?.id ?? null,
      }}
    />
  )
}

function CreateForm({
  kind,
  settings,
  timeZone,
  start,
}: {
  kind: Kind
  settings: CredentialSettings
  timeZone: string
  start: Start
}) {
  const { t } = useTranslation('credentials')
  const me = useAuth().me
  const navigate = useNavigate()
  const toast = useToast()
  const requests = kind === 'requests'
  const list = `/admin/credentials/${kind}`
  const expiryLabel = useId()
  const authHelp = useId()

  const [title, setTitle] = useState(start.title)
  const [message, setMessage] = useState(start.message)
  const [recipientName, setRecipientName] = useState(start.recipientName)
  const [recipientEmail, setRecipientEmail] = useState(start.recipientEmail)
  const [authMode, setAuthMode] = useState<CredentialAuthMode>(() => {
    const mode = start.authMode ?? settings.defaultAuth ?? 'Otp'
    return !requests && mode === 'None' ? 'Otp' : mode
  })
  const [expiry, setExpiry] = useState<Expiry>(() => presetForDays(settings.defaultExpiryDays ?? 7))
  const [views, setViews] = useState(String(settings.defaultViews ?? 1))
  const [notify, setNotify] = useState({
    opened: false,
    submitted: requests,
    viewed: !requests,
    usedUp: !requests,
    locked: true,
  })
  const [fields, setFields] = useState<DraftField[]>(() => start.specs.map(fromSpec))
  const [templateId, setTemplateId] = useState(start.templateId)
  const [openId, setOpenId] = useState<string | null>(null)
  const [saveTemplate, setSaveTemplate] = useState(false)
  const [picking, setPicking] = useState(false)
  const [preview, setPreview] = useState(false)
  const [busy, setBusy] = useState(false)
  const [tried, setTried] = useState(false)
  const [errors, setErrors] = useState<Record<string, FieldErrors>>({})
  const [valueErrors, setValueErrors] = useState<Record<string, ValueError>>({})
  const [formErrors, setFormErrors] = useState<Record<string, string>>({})
  const [problems, setProblems] = useState<string[]>([])
  const [created, setCreated] = useState<Created | null>(null)

  useDetailCrumb(t(`create.${kind}.title`), list, t(`list.${kind}.title`))

  const maxViews = settings.maxViews ?? 5

  /** The rows with a problem and, for the alert at the bottom, each problem in words. */
  const check = () => {
    const rows = checkFields(fields, t)
    const form: Record<string, string> = {}
    const found: string[] = []
    const fail = (key: string, inline: string, summary: string) => {
      form[key] = inline
      found.push(summary)
    }

    if (!title.trim()) {
      fail('title', t('errors.required', { name: t('create.name') }), t('create.errorName'))
    }
    fields.forEach((field, i) => {
      const row = rows[field.uid]
      if (!row) {
        return
      }
      const name = field.label || field.key
      const other = fields.slice(0, i).find((f) => f.key.trim() === field.key.trim())
      found.push(
        row.key && other
          ? t('create.errorDuplicate', { name, other: other.label || other.key })
          : t('create.errorField', { name }),
      )
    })
    if (fields.length === 0) {
      found.push(t('create.errorNoFields'))
    }
    if (!recipientName.trim()) {
      fail('recipientName', t('errors.required', { name: t('create.partnerName') }), t('create.errorPartner'))
    }
    if (!recipientEmail.trim()) {
      fail(
        'recipientEmail',
        authMode === 'Otp'
          ? t('errors.recipientEmail')
          : t('errors.required', { name: t('create.partnerEmail') }),
        t('create.errorEmail'),
      )
    } else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(recipientEmail.trim())) {
      fail('recipientEmail', t('errors.email'), t('create.errorEmailBad'))
    }
    if (!requests && !(Number(views) >= 1 && Number(views) <= maxViews)) {
      fail('maxViews', t('create.errorViews', { max: maxViews }), t('create.errorViews', { max: maxViews }))
    }
    return { rows, form, found }
  }

  /** The values of a share link, checked the way the partner form checks its own. */
  const checkValues = async () => {
    if (requests) {
      return {}
    }
    const limits = {
      maxFileMb: settings.maxFileMb ?? 10,
      extensions: settings.fileExtensions ?? [],
    }
    const found: Record<string, ValueError> = {}
    for (const field of fields) {
      const value = { text: field.value, file: field.file, passphrase: field.passphrase }
      const problem = await checkValue(toSpec(field), value, limits, field.label || t('builder.value'), t)
      if (problem) {
        found[field.uid] = problem
      }
    }
    return found
  }

  const submit = async () => {
    const badValues = await checkValues()
    setValueErrors(badValues)
    const result = check()
    for (const field of fields) {
      if (badValues[field.uid] && !result.rows[field.uid]) {
        result.found.push(t('create.errorField', { name: field.label || field.key }))
      }
    }
    setTried(true)
    setErrors(result.rows)
    setFormErrors(result.form)
    setProblems(result.found)
    if (result.found.length > 0) {
      return
    }
    setBusy(true)
    try {
      const response = await linkApi[kind].create({
        title: title.trim(),
        message: message.trim() || null,
        recipientName: recipientName.trim(),
        recipientEmail: recipientEmail.trim(),
        authMode,
        expiresAt: expiryInstant(expiry),
        maxViews: requests ? 1 : Number(views),
        notify,
        fields: fields.map(toSpec),
        values: requests ? [] : fields.map(toInput),
        templateId,
        saveAsTemplate: saveTemplate ? title.trim() : null,
      })
      await refreshCredentials()
      setCreated({
        link: response.data.data!,
        authMode,
        recipientName: recipientName.trim(),
        recipientEmail: recipientEmail.trim(),
        maxViews: requests ? 1 : Number(views),
      })
    } catch (error) {
      if (error instanceof ApiError && error.errors?.length) {
        const server = serverErrors(error.errors, fields)
        setErrors(server.byField)
        setFormErrors(Object.fromEntries(server.rest.map((x) => [x.field, x.message])))
        setProblems(error.errors.map((x) => x.errorMessage ?? ''))
      } else {
        toast.show({ tone: 'danger', title: t('create.failed'), text: errorText(error) })
      }
    } finally {
      setBusy(false)
    }
  }

  // Once someone has tried, the marks follow what is typed.
  const shown = tried ? check() : null
  const specErrors = shown && Object.keys(shown.rows).length > 0 ? shown.rows : tried ? {} : errors
  const rowErrors = { ...specErrors }
  for (const [uid, problem] of Object.entries(valueErrors)) {
    rowErrors[uid] = { ...rowErrors[uid], value: problem.text, valueOn: problem.on }
  }
  const setValueError = (uid: string, problem: ValueError | undefined) =>
    setValueErrors((current) => {
      const next = { ...current }
      if (problem) {
        next[uid] = problem
      } else {
        delete next[uid]
      }
      return next
    })
  const fieldError = (key: string) => (shown ? (shown.form[key] ?? formErrors[key]) : undefined)
  const valueFound = fields
    .filter((field) => valueErrors[field.uid] && !shown?.rows[field.uid])
    .map((field) => t('create.errorField', { name: field.label || field.key }))
  const found = shown ? [...shown.found, ...valueFound] : []
  const summary = found.length > 0 ? found : problems

  const change = (next: DraftField[]) => {
    // A field that is gone or has another type no longer has the value the problem was about.
    setValueErrors((current) =>
      Object.fromEntries(
        Object.entries(current).filter(
          ([uid]) => next.find((f) => f.uid === uid)?.type === fields.find((f) => f.uid === uid)?.type,
        ),
      ),
    )
    setFields(next)
    setErrors({})
    setProblems([])
    setFormErrors({})
  }

  const sentence = (list: string[]) => {
    const text = `${list.join('; ')}.`
    return text.charAt(0).toUpperCase() + text.slice(1)
  }

  const notifyRow = (key: keyof typeof notify, label: string) => (
    <label className="ui-choice">
      <Checkbox
        checked={notify[key]}
        onChange={(e) => setNotify((n) => ({ ...n, [key]: e.target.checked }))}
      />
      <span className="ui-label">{label}</span>
    </label>
  )

  const expiryField = (
    <div className="ui-field">
      <span className="ui-label" id={expiryLabel}>
        {t('expiry.label')}
      </span>
      <ExpiryPicker
        labelledBy={expiryLabel}
        value={expiry}
        onChange={setExpiry}
        maxDays={settings.maxExpiryDays ?? 30}
        timeZone={timeZone}
        short={!requests}
      />
      {fieldError('expiresAt') ? (
        <span className="ui-help ui-help--error">{fieldError('expiresAt')}</span>
      ) : null}
    </div>
  )

  return (
    <Page split>
      <BackHead
        to={list}
        label={t(`create.${kind}.back`)}
        actions={
          <>
            {requests ? (
              <Button variant="secondary" disabled={fields.length === 0} onClick={() => setPreview(true)}>
                <IconExternal />
                {t('create.preview')}
              </Button>
            ) : null}
            <Button variant="primary" loading={busy} onClick={() => void submit()}>
              <IconLock />
              {t('create.submit')}
            </Button>
          </>
        }
      >
        <h1 className="ui-page-title">{t(`create.${kind}.title`)}</h1>
        <p className="ui-page-desc">{t(`create.${kind}.desc`)}</p>
      </BackHead>

      <div className="ui-tpl ui-tpl--html">
        <div className="ui-tpl__main">
          <Field label={t('create.name')} required help={t('create.nameHelp')} error={fieldError('title')}>
            {({ id, describedBy, invalid }) => (
              <Input
                id={id}
                aria-describedby={describedBy}
                invalid={invalid}
                maxLength={200}
                value={title}
                onChange={(e) => setTitle(e.target.value)}
              />
            )}
          </Field>
          <Field label={t('create.message')} error={fieldError('message')}>
            {({ id, describedBy, invalid }) => (
              <Textarea
                id={id}
                aria-describedby={describedBy}
                invalid={invalid}
                rows={2}
                maxLength={2000}
                value={message}
                onChange={(e) => setMessage(e.target.value)}
              />
            )}
          </Field>
          <Card
            title={t(`create.${kind}.fieldsTitle`)}
            desc={t(`create.${kind}.fieldsDesc`)}
            actions={
              <span className="ui-badge">
                {t(requests ? 'builder.count' : 'builder.items', { count: fields.length })}
              </span>
            }
          >
            <FieldBuilder
              fields={fields}
              onChange={change}
              withValues={!requests}
              errors={rowErrors}
              onValueError={setValueError}
              openId={openId}
              onOpenId={setOpenId}
              settings={settings}
              onInsert={() => setPicking(true)}
              showHint={requests}
            />
          </Card>
          {hasPermission(me, 'credential_templates.manage') ? (
            <label className="ui-choice">
              <Checkbox checked={saveTemplate} onChange={(e) => setSaveTemplate(e.target.checked)} />
              <span className="ui-label">{t('create.saveTemplate')}</span>
            </label>
          ) : null}
          {summary.length > 0 ? (
            <Alert tone="danger" title={t('create.errorTitle', { count: summary.length })}>
              {sentence(summary)}
            </Alert>
          ) : null}
        </div>

        <SettingsColumn
          title={t('create.settingsLabel')}
          sections={[
            {
              title: t('create.sendTo'),
              content: (
                <>
                  <Field label={t('create.partnerName')} required error={fieldError('recipientName')}>
                    {({ id, describedBy, invalid }) => (
                      <Input
                        id={id}
                        aria-describedby={describedBy}
                        invalid={invalid}
                        maxLength={200}
                        value={recipientName}
                        onChange={(e) => setRecipientName(e.target.value)}
                      />
                    )}
                  </Field>
                  <Field label={t('create.partnerEmail')} required error={fieldError('recipientEmail')}>
                    {({ id, describedBy, invalid }) => (
                      <Input
                        id={id}
                        aria-describedby={describedBy}
                        invalid={invalid}
                        type="email"
                        placeholder={t('create.emailPlaceholder')}
                        value={recipientEmail}
                        onChange={(e) => setRecipientEmail(e.target.value)}
                      />
                    )}
                  </Field>
                </>
              ),
            },
            {
              title: t('create.authTitle'),
              content: (
                <>
                  <div
                    className="ui-seg ui-seg--block"
                    role="radiogroup"
                    aria-label={t('create.authGroup')}
                    aria-describedby={authHelp}
                    onKeyDown={moveRadio}
                  >
                    {(['Otp', 'Passcode', 'None'] as const).map((mode) => {
                      const blocked = !requests && mode === 'None'
                      return (
                        <button
                          key={mode}
                          type="button"
                          className="ui-seg__item"
                          role="radio"
                          aria-checked={authMode === mode}
                          aria-disabled={blocked || undefined}
                          title={blocked ? t('create.noneBlocked') : undefined}
                          tabIndex={authMode === mode ? 0 : -1}
                          onClick={blocked ? undefined : () => setAuthMode(mode)}
                        >
                          {t(`authShort.${mode}`)}
                        </button>
                      )
                    })}
                  </div>
                  <span className="ui-help" id={authHelp}>
                    {t(`authHelp.${authMode}`)}
                    {requests ? '' : ` ${t('create.noneBlocked')}.`}
                  </span>
                </>
              ),
            },
            {
              title: t('create.limits'),
              content: (
                <>
                  {requests ? (
                    expiryField
                  ) : (
                    <div className="ui-grid ui-grid--2">
                      <Field label={t('create.views')} required error={fieldError('maxViews')}>
                        {({ id, describedBy, invalid }) => (
                          <Input
                            id={id}
                            aria-describedby={describedBy}
                            invalid={invalid}
                            type="number"
                            min={1}
                            max={maxViews}
                            value={views}
                            onChange={(e) => setViews(e.target.value)}
                          />
                        )}
                      </Field>
                      {expiryField}
                    </div>
                  )}
                  <p className="ui-meta">
                    {requests ? t('create.sendsHelp') : t('create.viewsHelp', { max: maxViews })}
                  </p>
                </>
              ),
            },
            {
              title: t('create.notify'),
              content: requests ? (
                <>
                  {notifyRow('opened', t('create.notifyOpened'))}
                  {notifyRow('submitted', t('create.notifySubmitted'))}
                  {notifyRow('locked', t('create.notifyLocked', { count: settings.lockAfter ?? 5 }))}
                </>
              ) : (
                <>
                  {notifyRow('viewed', t('create.notifyViewed'))}
                  {notifyRow('usedUp', t('create.notifyUsedUp'))}
                  {notifyRow('locked', t('create.notifyLocked', { count: settings.lockAfter ?? 5 }))}
                </>
              ),
            },
          ]}
        />
      </div>

      {picking ? (
        <TemplatePicker
          kind={kind}
          onClose={() => setPicking(false)}
          onPick={(template) => {
            const taken = fields.map((f) => f.key)
            const added = (template.fields ?? []).slice(0, MAX_FIELDS - fields.length).map((spec) => {
              const field = fromSpec(spec)
              field.key = uniqueKey(field.key || emptyField().key, taken)
              taken.push(field.key)
              return field
            })
            change([...fields, ...added])
            setTemplateId(template.id ?? null)
            setPicking(false)
          }}
        />
      ) : null}

      {preview ? (
        <PreviewDialog
          title={title}
          message={message}
          specs={fields.map(toSpec)}
          limits={{
            maxFileMb: settings.maxFileMb ?? 10,
            extensions: settings.fileExtensions ?? [],
          }}
          creator={me?.fullName ?? ''}
          onClose={() => setPreview(false)}
        />
      ) : null}

      {created ? (
        <CreatedDialog
          kind={kind}
          created={created}
          timeZone={timeZone}
          onDone={() => void navigate({ to: list })}
        />
      ) : null}
    </Page>
  )
}

/** The partner's form with the fields as they are now. Nothing is created or sent. */
function PreviewDialog({
  title,
  message,
  specs,
  limits,
  creator,
  onClose,
}: {
  title: string
  message: string
  specs: CredentialFieldSpec[]
  limits: FileLimits
  creator: string
  onClose: () => void
}) {
  const { t } = useTranslation('credentials')
  const [values, setValues] = useState<PublicValues>({})
  const [errors, setErrors] = useState<Record<string, ValueError>>({})
  return (
    <Dialog
      open
      onOpenChange={(open) => !open && onClose()}
      size="md"
      title={title.trim() || t('create.requests.title')}
      description={t('create.previewNote')}
      icon={<IconExternal />}
      iconTone="primary"
      footer={
        <Button variant="primary" onClick={onClose}>
          {t('create.close')}
        </Button>
      }
    >
      <div className="ui-stack">
        {message.trim() ? (
          <Alert tone="info" role="note" title={t('public.message', { name: creator })}>
            {message}
          </Alert>
        ) : null}
        <p className="ui-meta">{t('public.formDesc', { count: specs.length })}</p>
        <PublicFields
          specs={specs}
          values={values}
          errors={errors}
          onChange={(key, value) => setValues((v) => ({ ...v, [key]: value }))}
          onError={(key, problem) =>
            setErrors((current) => {
              const next = { ...current }
              if (problem) {
                next[key] = problem
              } else {
                delete next[key]
              }
              return next
            })
          }
          limits={limits}
        />
      </div>
    </Dialog>
  )
}
