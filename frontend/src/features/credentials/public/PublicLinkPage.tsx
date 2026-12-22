import { useParams } from '@tanstack/react-router'
import { useEffect, useState, type FormEvent, type ReactNode } from 'react'
import { Trans, useTranslation } from 'react-i18next'
import { ApiError } from '@/shared/api/errors'
import {
  postApiPublicLinksCode,
  postApiPublicLinksFilesFieldId,
  postApiPublicLinksLeave,
  postApiPublicLinksOpen,
  postApiPublicLinksSubmit,
  postApiPublicLinksVerify,
} from '@/shared/api/generated/endpoints/public-links/public-links'
import type {
  CodeSent,
  CredentialFieldSpec,
  PublicField,
  PublicLink,
  PublicVisit,
  SubmitReceipt,
} from '@/shared/api/generated/models'
import { Steps } from '@/shared/ui/admin'
import { Button, Field, Input, Progress, Skeleton, Textarea } from '@/shared/ui/controls'
import { OtpInput } from '@/shared/ui/domain'
import { Alert, useToast } from '@/shared/ui/feedback'
import {
  IconCheckCircle,
  IconCopy,
  IconDownload,
  IconEye,
  IconLink,
  IconLock,
  IconMail,
  IconSend,
  IconWarning,
  IconXCircle,
} from '@/shared/ui/icons'
import { clockTime, copyText, errorText, fileSizeText, fullDate, fullStamp, shortStamp } from '../common'
import { emptyValue, toInput } from '../fields'
import { DEFAULT_TIME_ZONE } from '../options'
import { PublicFields, type PublicValues } from './PublicFields'
import { checkValue, isDecimal, nameInSentence, withComma, type ValueError } from '../valueRules'
import { PublicShell } from './PublicShell'

type Stage =
  | { name: 'loading' }
  | { name: 'failed' }
  | { name: 'gate'; expired?: boolean }
  | { name: 'code'; sent: CodeSent }
  | { name: 'visit'; visit: PublicVisit }
  | { name: 'done'; receipt: SubmitReceipt; sent: SentField[]; total: number }
  | { name: 'unavailable' }
  | { name: 'locked' }

/** A field the partner filled in, named on the receipt page; its value is not kept. */
type SentField = { key: string; label: string; vault: boolean }

export function PublicLinkPage() {
  const { token } = useParams({ strict: false }) as { token: string }
  return <Page key={token} token={token} />
}

/** The request options of every call about this link: the token travels in a header, never in the address. */
const headers = (token: string, session?: string) => ({
  headers: { 'X-Link-Token': token, ...(session ? { 'X-Link-Session': session } : {}) },
})

function Page({ token }: { token: string }) {
  const { t } = useTranslation('credentials')
  const [link, setLink] = useState<PublicLink>({})
  const [stage, setStage] = useState<Stage>({ name: 'loading' })
  const [attempt, setAttempt] = useState(0)

  useEffect(() => {
    let current = true
    postApiPublicLinksOpen(headers(token))
      .then((response) => {
        if (!current) {
          return
        }
        const data = response.data.data ?? {}
        setLink(data)
        if (data.state === 'locked') {
          setStage({ name: 'locked' })
        } else if (data.state !== 'ready') {
          setStage({ name: 'unavailable' })
        } else if (data.visit) {
          setStage({ name: 'visit', visit: data.visit })
        } else {
          setStage({ name: 'gate' })
        }
      })
      .catch(() => {
        if (current) {
          setStage({ name: 'failed' })
        }
      })
    return () => {
      current = false
    }
  }, [token, attempt])

  /** Errors that end the page whatever step it is on. */
  const ended = (error: unknown): boolean => {
    if (!(error instanceof ApiError)) {
      return false
    }
    if (error.code === 'CRED_LINK_UNAVAILABLE') {
      setStage({ name: 'unavailable' })
      return true
    }
    if (error.code === 'CRED_LINK_LOCKED') {
      setStage({ name: 'locked' })
      return true
    }
    if (error.code === 'CRED_SESSION_EXPIRED') {
      setStage({ name: 'gate', expired: true })
      return true
    }
    return false
  }

  const share = link.kind === 'Share'
  const company = link.companyName || t('brand.name', { ns: 'common' })
  const timeZone = link.timeZone || DEFAULT_TIME_ZONE

  const body = () => {
    switch (stage.name) {
      case 'loading':
        return <Skeleton />
      case 'failed':
        return (
          <Notice
            icon={<IconXCircle />}
            tone="warning"
            title={t('public.errorPageTitle')}
            text={t('public.errorPageText')}
          >
            <Button
              variant="secondary"
              onClick={() => {
                setStage({ name: 'loading' })
                setAttempt((n) => n + 1)
              }}
            >
              {t('public.retry')}
            </Button>
          </Notice>
        )
      case 'unavailable':
        return (
          <Notice
            icon={<IconLink />}
            tone="warning"
            title={t('public.unavailableTitle')}
            text={t('public.unavailableText')}
          />
        )
      case 'locked':
        return (
          <Notice
            icon={<IconLock />}
            tone="danger"
            title={t('public.lockedTitle')}
            text={t('public.lockedText', { count: link.lockAfter || 5 })}
          />
        )
      case 'gate':
        return (
          <>
            {stage.expired ? <Alert tone="warning">{t('public.sessionEnded')}</Alert> : null}
            <Gate
              token={token}
              link={link}
              timeZone={timeZone}
              ended={ended}
              onCode={(sent) => setStage({ name: 'code', sent })}
              onVisit={(visit) => setStage({ name: 'visit', visit })}
            />
          </>
        )
      case 'code':
        return (
          <CodeStep
            token={token}
            email={link.maskedEmail ?? ''}
            sent={stage.sent}
            timeZone={timeZone}
            ended={ended}
            onSent={(sent) => setStage({ name: 'code', sent })}
            onVisit={(visit) => setStage({ name: 'visit', visit })}
          />
        )
      case 'visit':
        return share ? (
          <ShareView token={token} link={link} visit={stage.visit} timeZone={timeZone} ended={ended} />
        ) : (
          <RequestForm
            token={token}
            link={link}
            visit={stage.visit}
            ended={ended}
            onDone={(receipt, sent, total) => setStage({ name: 'done', receipt, sent, total })}
          />
        )
      case 'done':
        return (
          <Done
            company={company}
            creator={link.creatorName ?? ''}
            timeZone={timeZone}
            receipt={stage.receipt}
            sent={stage.sent}
            total={stage.total}
          />
        )
    }
  }

  // Only a link that can still be used says who it is from and for whom.
  const step = stepOf(stage.name)
  const viewsAfter =
    share && stage.name === 'visit' ? (stage.visit.maxViews ?? 1) - (stage.visit.viewNumber ?? 1) : undefined

  return (
    <PublicShell
      company={company}
      panel={step === undefined ? undefined : { link, timeZone, viewsAfter }}
      support={step !== undefined}
    >
      {step === undefined ? null : (
        <Steps
          size="sm"
          label={t('public.steps')}
          current={step}
          steps={[
            t('public.stepVerify'),
            t(share ? 'public.stepView' : 'public.stepFill'),
            t(share ? 'public.stepClose' : 'public.stepSent'),
          ]}
        />
      )}
      {body()}
    </PublicShell>
  )
}

/** Where the partner is in the three steps; undefined on the pages that have none. */
function stepOf(stage: Stage['name']): number | undefined {
  switch (stage) {
    case 'gate':
    case 'code':
      return 0
    case 'visit':
      return 1
    case 'done':
      return 3
    default:
      return undefined
  }
}

function Notice({
  icon,
  tone,
  title,
  text,
  children,
}: {
  icon: ReactNode
  tone: 'danger' | 'warning'
  title: string
  text: string
  children?: ReactNode
}) {
  return (
    <div className="ui-auth__hero">
      <span className={`ui-empty__icon ui-empty__icon--${tone}`}>{icon}</span>
      <div>
        <h1 className="ui-auth__title">{title}</h1>
        <p className="ui-auth__desc">{text}</p>
      </div>
      {children}
    </div>
  )
}

/** Before the check: who asks for what, and the way to prove being the recipient. */
function Gate({
  token,
  link,
  timeZone,
  ended,
  onCode,
  onVisit,
}: {
  token: string
  link: PublicLink
  timeZone: string
  ended: (error: unknown) => boolean
  onCode: (sent: CodeSent) => void
  onVisit: (visit: PublicVisit) => void
}) {
  const { t } = useTranslation('credentials')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()
  const [passcode, setPasscode] = useState('')
  const share = link.kind === 'Share'
  const byPasscode = link.authMode === 'Passcode'
  const values = {
    creator: link.creatorName,
    title: link.title,
    count: link.fieldCount,
    email: link.maskedEmail,
  }

  const fail = (e: unknown) => {
    if (!ended(e)) {
      setError(wrongCodeText(e, t) ?? errorText(e) ?? t('actions.failed'))
    }
  }

  const send = async () => {
    setBusy(true)
    setError(undefined)
    try {
      const response = await postApiPublicLinksCode(headers(token))
      onCode(response.data.data!)
    } catch (e) {
      fail(e)
    } finally {
      setBusy(false)
    }
  }

  const enter = async (event: FormEvent) => {
    event.preventDefault()
    if (!passcode.trim()) {
      setError(t('errors.required', { name: t('public.passLabel') }))
      return
    }
    setBusy(true)
    setError(undefined)
    try {
      const response = await postApiPublicLinksVerify({ code: passcode.trim() }, headers(token))
      onVisit(response.data.data!.visit!)
    } catch (e) {
      fail(e)
    } finally {
      setBusy(false)
    }
  }

  return (
    <>
      <div>
        <h1 className="ui-auth__title">
          {byPasscode
            ? t('public.passTitle')
            : t(share ? 'public.gateShareTitle' : 'public.gateRequestTitle')}
        </h1>
        <p className="ui-auth__desc">
          {byPasscode ? (
            t(share ? 'public.passDescShare' : 'public.passDesc', values)
          ) : (
            <Trans
              t={t}
              i18nKey={share ? 'public.gateShareDesc' : 'public.gateRequestDesc'}
              count={link.fieldCount}
              values={values}
              components={{ 1: <strong /> }}
            />
          )}
        </p>
      </div>
      {share ? (
        <Alert
          tone="warning"
          role="note"
          icon={<IconEye />}
          title={t('public.gateViews', {
            count: link.viewsLeft,
            time: link.expiresAt ? fullStamp(link.expiresAt, timeZone) : '',
          })}
        >
          {t('public.viewCost')}
        </Alert>
      ) : link.message ? (
        <Alert
          tone="info"
          role="note"
          icon={<IconMail />}
          title={t('public.message', { name: link.creatorName })}
        >
          {link.message}
        </Alert>
      ) : null}
      {byPasscode ? (
        <form className="ui-auth__form" onSubmit={(e) => void enter(e)} noValidate>
          <Field label={t('public.passLabel')} help={t('public.passHelp')} error={error}>
            {({ id, describedBy, invalid }) => (
              <Input
                id={id}
                aria-describedby={describedBy}
                invalid={invalid}
                className="ui-mono"
                autoComplete="off"
                autoCapitalize="characters"
                spellCheck={false}
                autoFocus
                value={passcode}
                onChange={(e) => setPasscode(e.target.value.toUpperCase())}
              />
            )}
          </Field>
          <Button variant="primary" size="lg" className="ui-btn--block" type="submit" loading={busy}>
            {t('public.continue')}
          </Button>
        </form>
      ) : (
        <div className="ui-auth__form">
          {error ? <Alert tone="danger">{error}</Alert> : null}
          <Button
            variant="primary"
            size="lg"
            className="ui-btn--block"
            loading={busy}
            onClick={() => void send()}
          >
            <IconMail />
            {t(share ? 'public.sendCodeView' : 'public.sendCode')}
          </Button>
        </div>
      )}
    </>
  )
}

function wrongCodeText(error: unknown, t: ReturnType<typeof useTranslation>['t']): string | undefined {
  if (!(error instanceof ApiError) || error.code !== 'CRED_CODE_INVALID') {
    return undefined
  }
  const remaining = (error.data as { remaining?: number } | undefined)?.remaining
  return remaining === undefined ? undefined : t('public.wrong', { count: remaining })
}

function CodeStep({
  token,
  email,
  sent,
  timeZone,
  ended,
  onSent,
  onVisit,
}: {
  token: string
  email: string
  sent: CodeSent
  timeZone: string
  ended: (error: unknown) => boolean
  onSent: (sent: CodeSent) => void
  onVisit: (visit: PublicVisit) => void
}) {
  const { t } = useTranslation('credentials')
  const [code, setCode] = useState('')
  const [error, setError] = useState<string>()
  const [busy, setBusy] = useState(false)
  const [now, setNow] = useState(() => Date.now())
  // The wait is counted on this device's clock from when the screen got the answer.
  const [readyAt, setReadyAt] = useState(() => Date.now() + (sent.resendAfterSeconds ?? 60) * 1000)
  const wait = Math.max(0, Math.ceil((readyAt - now) / 1000))

  useEffect(() => {
    const timer = window.setInterval(() => setNow(Date.now()), 1000)
    return () => window.clearInterval(timer)
  }, [])

  const fail = (e: unknown) => {
    if (!ended(e)) {
      setError(wrongCodeText(e, t) ?? errorText(e) ?? t('actions.failed'))
    }
  }

  const verify = async () => {
    if (code.length < 6) {
      return
    }
    setBusy(true)
    setError(undefined)
    try {
      const response = await postApiPublicLinksVerify({ code }, headers(token))
      onVisit(response.data.data!.visit!)
    } catch (e) {
      fail(e)
    } finally {
      setBusy(false)
    }
  }

  const resend = async () => {
    setError(undefined)
    try {
      const response = await postApiPublicLinksCode(headers(token))
      setCode('')
      setNow(Date.now())
      setReadyAt(Date.now() + (response.data.data?.resendAfterSeconds ?? 60) * 1000)
      onSent(response.data.data!)
    } catch (e) {
      fail(e)
    }
  }

  return (
    <>
      <div>
        <h1 className="ui-auth__title">{t('public.codeTitle')}</h1>
        <p className="ui-auth__desc">
          <Trans
            t={t}
            i18nKey="public.codeSent"
            values={{ email, time: clockTime(sent.sentAt ?? '', timeZone), minutes: sent.codeMinutes }}
            components={{ 1: <strong /> }}
          />
        </p>
      </div>
      <form
        className="ui-auth__form"
        onSubmit={(e) => {
          e.preventDefault()
          void verify()
        }}
      >
        <div className="ui-field">
          <span className="ui-label">{t('public.codeLabel')}</span>
          <OtpInput
            value={code}
            onChange={setCode}
            label={t('public.codeLabel')}
            invalid={!!error}
            autoFocus
          />
          {error ? (
            <span className="ui-help ui-help--error" role="alert">
              {error}
            </span>
          ) : (
            <span className="ui-help">{t('public.codeHelp')}</span>
          )}
        </div>
        <Button variant="primary" size="lg" className="ui-btn--block" type="submit" loading={busy}>
          {t('public.confirm')}
        </Button>
      </form>
      <div className="ui-auth__foot">
        {t('public.notReceived')}{' '}
        <button
          type="button"
          className="ui-btn ui-btn--link"
          disabled={wait > 0}
          onClick={() => void resend()}
        >
          {wait > 0
            ? t('public.resendIn', { time: `${Math.floor(wait / 60)}:${String(wait % 60).padStart(2, '0')}` })
            : t('public.resend')}
        </button>
      </div>
    </>
  )
}

/** Tells the server the visitor has gone, so a used view can be closed at once. */
function useLeave(token: string, session: string) {
  useEffect(() => {
    const leave = () => {
      void postApiPublicLinksLeave({ ...headers(token, session), keepalive: true }).catch(() => undefined)
    }
    window.addEventListener('pagehide', leave)
    return () => window.removeEventListener('pagehide', leave)
  }, [token, session])
}

function RequestForm({
  token,
  link,
  visit,
  ended,
  onDone,
}: {
  token: string
  link: PublicLink
  visit: PublicVisit
  ended: (error: unknown) => boolean
  onDone: (receipt: SubmitReceipt, sent: SentField[], total: number) => void
}) {
  const { t } = useTranslation('credentials')
  const [values, setValues] = useState<PublicValues>({})
  const [errors, setErrors] = useState<Record<string, ValueError>>({})
  const [failure, setFailure] = useState<string>()
  const [busy, setBusy] = useState(false)
  const specs = (visit.fields ?? []).map((f) => f.spec!)
  const count = Object.keys(errors).length
  const isEmpty = (spec: CredentialFieldSpec) => {
    const value = values[spec.key ?? ''] ?? emptyValue
    return spec.type === 'File' ? !value.file : !value.text.trim()
  }
  const empty = specs.filter(isEmpty)
  const filled = specs.length - empty.length
  const limits = { maxFileMb: visit.maxFileMb ?? 10, extensions: visit.fileExtensions ?? [] }
  // An optional field left blank is not sent, so the button does not count it.
  const sending = specs.length - empty.filter((spec) => !spec.required).length

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    const found: Record<string, ValueError> = {}
    for (const spec of specs) {
      const value = values[spec.key ?? ''] ?? emptyValue
      const problem = await checkValue(spec, value, limits, spec.label ?? '', t)
      if (problem) {
        found[spec.key ?? ''] = problem
      }
    }
    setErrors(found)
    setFailure(undefined)
    if (Object.keys(found).length > 0) {
      return
    }
    setBusy(true)
    try {
      const response = await postApiPublicLinksSubmit(
        {
          values: specs.map((spec) => {
            const value = values[spec.key ?? ''] ?? emptyValue
            return toInput({
              key: spec.key ?? '',
              type: spec.type!,
              value: value.text,
              file: value.file,
              passphrase: value.passphrase,
            })
          }),
        },
        headers(token, visit.sessionToken),
      )
      onDone(
        response.data.data!,
        specs
          .filter((spec) => !isEmpty(spec))
          .map((spec) => ({
            key: spec.key ?? '',
            label: spec.label ?? '',
            vault: !!spec.secret && spec.type !== 'File',
          })),
        specs.length,
      )
    } catch (e) {
      if (ended(e)) {
        return
      }
      if (e instanceof ApiError && e.errors?.length) {
        setErrors(
          Object.fromEntries(
            e.errors.map((x) => [(x.field ?? '').replace(/^values\./, ''), { text: x.errorMessage ?? '' }]),
          ),
        )
      } else {
        setFailure(errorText(e) ?? t('actions.failed'))
      }
    } finally {
      setBusy(false)
    }
  }

  return (
    <>
      <div>
        <h1 className="ui-auth__title">{link.title}</h1>
        <p className="ui-auth__desc">{t('public.formDesc')}</p>
      </div>
      <div className="ui-cell-meter">
        <span>
          <strong>
            {filled}/{specs.length}
          </strong>{' '}
          {t('public.filled')}
        </span>
        <Progress percent={(100 * filled) / (specs.length || 1)} />
        {count > 0 ? (
          <span className="ui-meta">{t('public.toFix', { count })}</span>
        ) : empty.length > 0 ? (
          <span className="ui-meta">
            {t('public.missing', { names: empty.map((spec) => spec.label).join(', ') })}
          </span>
        ) : null}
      </div>
      {/* A link with no check has no gate page, so the sender's message shows here. */}
      {link.message && link.authMode === 'None' ? (
        <Alert
          tone="info"
          role="note"
          icon={<IconMail />}
          title={t('public.message', { name: link.creatorName })}
        >
          {link.message}
        </Alert>
      ) : null}
      {count > 0 ? (
        <Alert tone="danger" title={t('public.errorTitle', { count })}>
          {t('public.errorText')}
        </Alert>
      ) : null}
      {failure ? <Alert tone="danger">{failure}</Alert> : null}
      <form className="ui-auth__form" onSubmit={(e) => void submit(e)} noValidate>
        <PublicFields
          specs={specs}
          values={values}
          errors={errors}
          limits={limits}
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
        />
        <Button variant="primary" size="lg" className="ui-btn--block" type="submit" loading={busy}>
          <IconSend />
          {t('public.submit', { count: sending })}
        </Button>
        <p className="ui-meta">{t('public.once')}</p>
      </form>
    </>
  )
}

function ShareView({
  token,
  link,
  visit,
  timeZone,
  ended,
}: {
  token: string
  link: PublicLink
  visit: PublicVisit
  timeZone: string
  ended: (error: unknown) => boolean
}) {
  const { t } = useTranslation('credentials')
  const toast = useToast()
  useLeave(token, visit.sessionToken ?? '')
  const left = (visit.maxViews ?? 1) - (visit.viewNumber ?? 1)

  const copy = (value: string) => void copyText(value, toast, t)

  const download = async (fieldId: string) => {
    try {
      const response = await postApiPublicLinksFilesFieldId(fieldId, headers(token, visit.sessionToken))
      const file = response.data.data!
      const bytes = Uint8Array.from(atob(file.fileBase64 ?? ''), (c) => c.charCodeAt(0))
      const url = URL.createObjectURL(new Blob([bytes], { type: 'application/octet-stream' }))
      const anchor = document.createElement('a')
      anchor.href = url
      anchor.download = file.fileName ?? 'file'
      anchor.click()
      URL.revokeObjectURL(url)
    } catch (e) {
      if (!ended(e)) {
        toast.show({ tone: 'danger', title: t('actions.failed'), text: errorText(e) })
      }
    }
  }

  const fields = visit.fields ?? []
  const number = visit.viewNumber ?? 1
  const max = visit.maxViews ?? 1

  const renderField = (field: PublicField) => {
    const spec = field.spec ?? {}
    const label = spec.label ?? ''
    const value = isDecimal(spec) ? withComma(field.value ?? '') : (field.value ?? '')
    if (isLong(spec)) {
      return (
        <div className="ui-field" key={field.id}>
          <div className="ui-label-row">
            <label className="ui-label" htmlFor={field.id}>
              {label}
            </label>
            <Button variant="ghost" size="sm" onClick={() => copy(value)}>
              <IconCopy />
              {t('public.copy')}
            </Button>
          </div>
          <Textarea id={field.id} className="ui-mono" rows={5} readOnly value={value} />
          {spec.hint ? <span className="ui-help">{spec.hint}</span> : null}
          {field.passphrase ? (
            <Field label={t('value.passphrase')}>
              {({ id }) => (
                <span className="ui-input-wrap">
                  <Input id={id} className="has-action" type="password" readOnly value={field.passphrase!} />
                  <Button
                    variant="ghost"
                    size="sm"
                    icon
                    className="ui-input-wrap__action"
                    aria-label={t('public.copyName', { name: t('value.passphrase') })}
                    onClick={() => copy(field.passphrase!)}
                  >
                    <IconCopy />
                  </Button>
                </span>
              )}
            </Field>
          ) : null}
        </div>
      )
    }
    return (
      <Field
        key={field.id}
        label={label}
        help={spec.secret ? t('public.secretCopy') : (spec.hint ?? undefined)}
      >
        {({ id, describedBy }) =>
          spec.type === 'File' ? (
            <div className="ui-row">
              <span className="ui-mono" id={id}>
                {field.fileName} · {fileSizeText(field.fileSize ?? 0)}
              </span>
              <Button variant="secondary" size="sm" onClick={() => void download(field.id ?? '')}>
                <IconDownload />
                {t('public.download')}
              </Button>
            </div>
          ) : (
            <span className="ui-input-wrap">
              <Input
                id={id}
                aria-describedby={describedBy}
                className={spec.secret ? 'has-action' : 'ui-mono has-action'}
                type={spec.secret ? 'password' : 'text'}
                readOnly
                value={value}
              />
              <Button
                variant="ghost"
                size="sm"
                icon
                className="ui-input-wrap__action"
                aria-label={t('public.copyName', { name: label })}
                onClick={() => copy(field.value ?? '')}
              >
                <IconCopy />
              </Button>
            </span>
          )
        }
      </Field>
    )
  }

  return (
    <>
      <div>
        <h1 className="ui-auth__title">{link.title}</h1>
        {link.message ? <p className="ui-auth__desc">{link.message}</p> : null}
      </div>
      {left > 0 ? (
        <Alert
          tone="warning"
          icon={<IconWarning />}
          title={t('public.leftTitle', {
            number,
            max,
            count: left,
            time: link.expiresAt ? shortStamp(link.expiresAt, timeZone) : '',
          })}
        >
          {t('public.leftText')}
        </Alert>
      ) : (
        <Alert tone="danger" icon={<IconWarning />} title={t('public.lastTitle', { number, max })}>
          {t('public.lastText')}
        </Alert>
      )}
      <div className="ui-auth__form">
        {pairs(fields).map((row) =>
          row.length === 1 ? (
            renderField(row[0]!)
          ) : (
            <div className="ui-grid ui-grid--2" key={row[0]!.id}>
              {row.map(renderField)}
            </div>
          ),
        )}
      </div>
    </>
  )
}

function isLong(spec: CredentialFieldSpec): boolean {
  return (
    spec.type === 'PrivateKey' ||
    spec.type === 'PublicKey' ||
    spec.type === 'Multiline' ||
    spec.type === 'Json'
  )
}

/** Rows of the content: a number (a port) shares its row with the short plain text that follows it. */
function pairs(fields: PublicField[]): PublicField[][] {
  const rows: PublicField[][] = []
  for (let i = 0; i < fields.length; i++) {
    const field = fields[i]!
    const next = fields[i + 1]
    if (field.spec?.type === 'Number' && next?.spec?.type === 'Text' && !next.spec.secret) {
      rows.push([field, next])
      i++
    } else {
      rows.push([field])
    }
  }
  return rows
}

function Done({
  company,
  creator,
  timeZone,
  receipt,
  sent,
  total,
}: {
  company: string
  creator: string
  timeZone: string
  receipt: SubmitReceipt
  sent: SentField[]
  /** How many the link asked for; optional ones may have been left empty. */
  total: number
}) {
  const { t } = useTranslation('credentials')
  const toast = useToast()
  const at = receipt.receivedAt ?? ''
  const reference = receipt.referenceCode ?? ''
  const count = receipt.count ?? sent.length
  const only = count === 1 ? sent[0] : undefined
  const summary = only
    ? t('public.doneOne', { company, name: nameInSentence(only.label) })
    : t(count < total ? 'public.doneSome' : 'public.doneAll', { company, count })
  return (
    <>
      <div className="ui-auth__hero">
        <span className="ui-empty__icon ui-empty__icon--success">
          <IconCheckCircle />
        </span>
        <div>
          <h1 className="ui-auth__title">{t('public.doneTitle')}</h1>
          <p className="ui-auth__desc">
            {summary}
            {receipt.ownerNotified ? ` ${t('public.doneNotified', { name: creator })}` : ''}
          </p>
        </div>
      </div>
      <section className="ui-receipt" aria-label={t('public.receipt')}>
        <div className="ui-receipt__head">
          <div className="ui-receipt__ref">
            <span className="ui-receipt__label">{t('public.reference')}</span>
            <span className="ui-receipt__code">{reference}</span>
          </div>
          <Button
            variant="ghost"
            size="sm"
            icon
            aria-label={t('public.copyReference')}
            onClick={() => void copyText(reference, toast, t)}
          >
            <IconCopy />
          </Button>
        </div>
        <ul className="ui-receipt__items">
          {sent.map((field) => (
            <li className="ui-receipt__item" key={field.key}>
              <IconCheckCircle />
              <span className="ui-receipt__name">{field.label}</span>
              {field.vault ? (
                <span className="ui-receipt__meta">
                  <IconLock />
                  {t('public.vault')}
                </span>
              ) : null}
            </li>
          ))}
        </ul>
        <div className="ui-receipt__foot">
          {t('public.receiptFoot', { count, time: `${clockTime(at, timeZone)}, ${fullDate(at, timeZone)}` })}
        </div>
      </section>
      <p className="ui-auth__desc">{t('public.doneFoot', { name: creator })}</p>
    </>
  )
}
