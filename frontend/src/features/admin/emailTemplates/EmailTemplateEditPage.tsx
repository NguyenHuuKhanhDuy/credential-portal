import { useDetailCrumb } from '@/app/detailCrumb'
import { useNavigate, useParams } from '@tanstack/react-router'
import { useQueryClient } from '@tanstack/react-query'
import { useEffect, useRef, useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import {
  useGetApiEmailTemplatesKey,
  usePostApiEmailTemplatesKeyLanguageTest,
  usePostApiEmailTemplatesKeyRestore,
  usePutApiEmailTemplatesKeyLanguage,
  getApiEmailTemplatesKey,
} from '@/shared/api/generated/endpoints/email-templates/email-templates'
import type { EmailTemplateDetail, EmailTemplateLanguageDetail } from '@/shared/api/generated/models'
import { ApiError } from '@/shared/api/errors'
import { hasPermission, useAuth } from '@/shared/auth/authStore'
import { errorText, formatRelative } from '@/shared/i18n'
import { AppLink } from '@/shared/lib/AppLink'
import { cn } from '@/shared/lib/cn'
import { Button, Input, Segmented, Skeleton } from '@/shared/ui/controls'
import { EmptyState, useToast } from '@/shared/ui/feedback'
import {
  IconActivity,
  IconChevronLeft,
  IconCheckCircle,
  IconXCircle,
  IconAlertCircle,
  IconCode,
  IconDownload,
  IconEye,
  IconLock,
  IconMail,
  IconMonitor,
  IconMore,
  IconPhone,
  IconRestore,
  IconSend,
} from '@/shared/ui/icons'
import { Dialog, Menu, MenuItem, MenuSeparator } from '@/shared/ui/overlays'
import { Page } from '@/shared/ui/layout'
import { collectChanges, diffField, useUnsavedChanges } from '@/shared/ui/UnsavedBar'
import { ContentBadge } from './ContentBadge'
import { ConflictHint, StaleAlert } from '@/shared/realtime/StaleAlert'
import { isStaleError, useRecordSync } from '@/shared/realtime/useRecordSync'
import { HtmlEditor, type HtmlEditorHandle } from './HtmlEditor'
import { HtmlPreview } from './HtmlPreview'
import { MAX_HTML_BYTES, utf8Bytes } from './htmlRules'
import {
  HTML_FIELD,
  LANGUAGES,
  fillPlain,
  fromServerIssues,
  previewDocument,
  toText,
  validateText,
  type FieldDef,
  type FieldIssue,
  type FieldName,
  type TemplateLanguage,
  type TemplateText,
} from './templateText'

type Drafts = Record<TemplateLanguage, TemplateText>
type Mode = 'code' | 'preview'
type PreviewSize = 'desktop' | 'mobile'

const TEST_PREFIX: Record<TemplateLanguage, string> = { vi: '[Thử]', en: '[Test]' }
const CHECK_DELAY = 500

function languageOf(detail: EmailTemplateDetail, language: TemplateLanguage): EmailTemplateLanguageDetail {
  return (detail.languages ?? []).find((item) => item.language === language) ?? {}
}

function fieldsOf(detail: EmailTemplateDetail): FieldDef[] {
  return (detail.fields ?? []).map((item) => ({
    name: item.name ?? '',
    limit: item.limit,
    required: item.required,
    multiline: item.multiline,
  }))
}

function savedOf(detail: EmailTemplateDetail): Drafts {
  const defs = fieldsOf(detail)
  return {
    vi: toText(languageOf(detail, 'vi').text?.fields, defs),
    en: toText(languageOf(detail, 'en').text?.fields, defs),
  }
}

/** The drafts as one level of fields, so that each field of each language merges on its own. */
function toFlat(drafts: Drafts, defs: FieldDef[]): Record<string, string> {
  return Object.fromEntries(
    LANGUAGES.flatMap((language) =>
      defs.map((def) => [`${language}.${def.name}`, drafts[language][def.name] ?? '']),
    ),
  )
}

function fromFlat(values: Record<string, string>, defs: FieldDef[]): Drafts {
  const pick = (language: TemplateLanguage) =>
    Object.fromEntries(defs.map((def) => [def.name, values[`${language}.${def.name}`] ?? '']))
  return { vi: pick('vi'), en: pick('en') } as Drafts
}

function short(value: unknown): string {
  const text = String(value ?? '')
    .replace(/\s+/g, ' ')
    .trim()
  if (text === '') {
    return '—'
  }
  return text.length > 40 ? `${text.slice(0, 40)}…` : text
}

function htmlSummary(value: unknown): string {
  const text = String(value ?? '')
  if (text.trim() === '') {
    return '—'
  }
  return `${text.split('\n').length} · ${(utf8Bytes(text) / 1024).toFixed(1)} KB`
}

// Variables inside a message are set in the mono face, as in the design.
function withCode(text: string): ReactNode[] {
  return text.split(/(\{\{[^{}]*\}\})/).map((part, index) => {
    if (part.startsWith('{{')) {
      return (
        <code key={index} className="ui-mono">
          {part}
        </code>
      )
    }
    return part
  })
}

function useDebounced<T>(value: T, delay: number): T {
  const [debounced, setDebounced] = useState(value)
  useEffect(() => {
    const handle = window.setTimeout(() => setDebounced(value), delay)
    return () => window.clearTimeout(handle)
  }, [value, delay])
  return debounced
}

export function EmailTemplateEditPage() {
  const { key } = useParams({ strict: false }) as { key: string }
  return <EmailTemplateLoader key={key} templateKey={key} />
}

function EmailTemplateLoader({ templateKey }: { templateKey: string }) {
  const { t } = useTranslation('admin')
  const query = useGetApiEmailTemplatesKey(templateKey, { query: { retry: false } })
  const detail = query.data?.data.data
  const name = t(`emailTemplates.items.${templateKey}.name`, { defaultValue: templateKey })
  useDetailCrumb(detail ? name : undefined, '/admin/settings/email-templates', t('emailTemplates.title'))

  if (!detail) {
    return (
      <Page>
        {query.isError ? (
          <EmptyState
            icon={<IconMail />}
            title={t('emailTemplates.loadFailed')}
            actions={
              <AppLink to="/admin/settings/email-templates" className="ui-btn ui-btn--secondary">
                {t('emailTemplates.edit.back')}
              </AppLink>
            }
          />
        ) : (
          <Skeleton />
        )}
      </Page>
    )
  }

  return <EditForm templateKey={templateKey} detail={detail} name={name} />
}

function EditForm({
  templateKey,
  detail,
  name,
}: {
  templateKey: string
  detail: EmailTemplateDetail
  name: string
}) {
  const { t, i18n } = useTranslation('admin')
  const toast = useToast()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const { me } = useAuth()
  const canManage = hasPermission(me, 'settings.manage')
  const canSeeAudit = hasPermission(me, 'audit.view')
  const variables = detail.variables ?? []
  const required = detail.required ?? []
  const context = { variables, required, links: detail.links ?? [] }
  const defs = fieldsOf(detail)
  const lineDefs = defs.filter((item) => item.name !== HTML_FIELD)

  const [drafts, setDrafts] = useState<Drafts>(() => savedOf(detail))
  const [language, setLanguage] = useState<TemplateLanguage>(i18n.language.startsWith('en') ? 'en' : 'vi')
  const [mode, setMode] = useState<Mode>('code')
  const [size, setSize] = useState<PreviewSize>('desktop')
  const [saving, setSaving] = useState(false)
  const [sending, setSending] = useState(false)
  const [restoreOpen, setRestoreOpen] = useState(false)
  const [serverIssues, setServerIssues] = useState<{
    language: TemplateLanguage
    issues: FieldIssue[]
  } | null>(null)
  const checked = useDebounced(drafts, CHECK_DELAY)
  const editor = useRef<HtmlEditorHandle>(null)
  const pending = useRef<{ insert?: string; jump?: number } | null>(null)

  const put = usePutApiEmailTemplatesKeyLanguage()
  const test = usePostApiEmailTemplatesKeyLanguageTest()

  const sync = useRecordSync({
    type: 'emailTemplate',
    id: templateKey,
    server: {
      values: toFlat(savedOf(detail), defs),
      version: detail.version,
      by: detail.versionedBy,
      at: detail.versionedAt,
    },
    draft: toFlat(drafts, defs),
    apply: (values) => setDrafts(fromFlat(values, defs)),
    refetch: () => invalidateTemplates(),
    saving,
  })
  const saved = fromFlat(sync.base, defs)
  const invalidateTemplates = () =>
    queryClient.invalidateQueries({
      predicate: (q) => typeof q.queryKey[0] === 'string' && q.queryKey[0].startsWith('/api/email-templates'),
    })

  const langName = (value: TemplateLanguage) => t(`emailTemplates.edit.language.${value}`)
  const fieldLabel = (field: FieldName) => t(`emailTemplates.edit.${field}`)
  const current = drafts[language]
  const view = languageOf(detail, language)
  const html = current[HTML_FIELD] ?? ''

  const dirtyLanguages = LANGUAGES.filter((value) =>
    defs.some((def) => drafts[value][def.name] !== saved[value][def.name]),
  )
  const several = dirtyLanguages.length > 1
  const changes = collectChanges(
    LANGUAGES.flatMap((value) =>
      defs.map((def) =>
        diffField(
          `tpl-${def.name}`,
          several ? `${fieldLabel(def.name)} · ${langName(value)}` : fieldLabel(def.name),
          saved[value][def.name] ?? '',
          drafts[value][def.name] ?? '',
          def.name === HTML_FIELD ? htmlSummary : short,
        ),
      ),
    ),
  )

  const issuesFor = (source: Drafts, value: TemplateLanguage): FieldIssue[] => {
    const own = validateText(source[value], defs, context)
    if (serverIssues && serverIssues.language === value) {
      for (const issue of serverIssues.issues) {
        if (!own.some((item) => item.field === issue.field)) {
          own.push(issue)
        }
      }
    }
    return own
  }
  const issuesOf = (value: TemplateLanguage) => issuesFor(checked, value)
  const errorCount = dirtyLanguages.reduce((total, value) => total + issuesOf(value).length, 0)
  const activeIssues = issuesOf(language)
  const htmlIssues = activeIssues.filter((item) => item.field === HTML_FIELD)

  const setField = (field: FieldName, value: string) => {
    setServerIssues(null)
    setDrafts((previous) => ({ ...previous, [language]: { ...previous[language], [field]: value } }))
  }

  const sentence = (text: string, withLine: boolean): string => {
    if (text === '') {
      return text
    }
    return (withLine ? text.charAt(0).toLowerCase() : text.charAt(0).toUpperCase()) + text.slice(1)
  }

  const issueText = (issue: FieldIssue | undefined): string | undefined => {
    if (!issue) {
      return undefined
    }
    const base = `emailTemplates.edit.error.`
    const attribute = issue.variable ?? ''
    let text: string
    switch (issue.code) {
      case 'required':
        text = t(`${base}required`)
        break
      case 'tooLong':
        text = t(`${base}tooLong`, { max: defs.find((item) => item.name === issue.field)?.limit ?? 0 })
        break
      case 'tooLarge':
        text = t(`${base}tooLarge`, { max: MAX_HTML_BYTES / 1024 })
        break
      case 'unknown':
        text = t(`${base}unknown`, { variable: `{{${issue.variable ?? ''}}}` })
        if (issue.suggestion) {
          text = `${text} ${t(`${base}didYouMean`, { suggestion: `{{${issue.suggestion}}}` })}`
        }
        break
      case 'missing':
        text = t(`${base}missing`, { variable: `{{${issue.variable ?? ''}}}` })
        break
      case 'forbiddenTag':
        text = t(`${base}forbiddenTag`, { tag: attribute })
        break
      case 'forbiddenAttribute':
        text = t(`${base}forbiddenAttribute`, { attribute })
        break
      case 'forbiddenUrl':
        text = t(`${base}forbiddenUrl`, { attribute })
        break
      case 'forbiddenImage':
        text = t(`${base}forbiddenImage`)
        break
      case 'linkMustBeVariable':
        text = issue.suggestion
          ? t(`${base}linkMustBeVariable`, { suggestion: `{{${issue.suggestion}}}` })
          : t(`${base}linkNotAllowed`)
        break
      default:
        text = t(`${base}syntax`, { example: '{{ten_nguoi_nhan}}' })
    }
    return sentence(text, Boolean(issue.line))
  }

  const onSave = async (): Promise<boolean> => {
    const failing = dirtyLanguages.filter((value) => issuesFor(drafts, value).length > 0)
    if (failing.length > 0) {
      setLanguage(failing.includes(language) ? language : (failing[0] ?? language))
      return false
    }
    setSaving(true)
    setServerIssues(null)
    try {
      let version = sync.version
      for (const [index, value] of dirtyLanguages.entries()) {
        if (index > 0) {
          // Each language is a save of its own, so the next one is made on the version just written.
          version = (await getApiEmailTemplatesKey(templateKey)).data.data?.version
        }
        await put.mutateAsync({
          key: templateKey,
          language: value,
          data: { fields: drafts[value] },
          params: { version },
        })
      }
      await invalidateTemplates()
      sync.accept()
      toast.show({ tone: 'success', title: t('emailTemplates.edit.saved') })
      return true
    } catch (error) {
      await invalidateTemplates()
      if (isStaleError(error)) {
        return false
      }
      if (error instanceof ApiError && error.code === 'EMAIL_TEMPLATE_INVALID') {
        const failed = dirtyLanguages.find((value) => validateText(drafts[value], defs, context).length === 0)
        setServerIssues({ language: failed ?? language, issues: fromServerIssues(error.data, defs) })
      }
      toast.show({
        tone: 'danger',
        title: error instanceof ApiError ? errorText(error.code, error.message) : errorText('NETWORK'),
      })
      return false
    } finally {
      setSaving(false)
    }
  }

  const changedFields = Array.from(
    new Set(
      dirtyLanguages.flatMap((value) =>
        defs
          .filter((def) => drafts[value][def.name] !== saved[value][def.name])
          .map((def) => fieldLabel(def.name)),
      ),
    ),
  )
  const languagesText = dirtyLanguages.map(langName).join(', ')
  const countSuffix =
    changedFields.length === 1
      ? `${changedFields[0] ?? ''} ${languagesText}`
      : `${changedFields.join(', ')} · ${languagesText}`

  const unsaved = useUnsavedChanges({
    changes,
    onSave,
    onDiscard: () => {
      setServerIssues(null)
      sync.discard()
    },
    saving,
    saveDisabled: errorCount > 0 || !!sync.stale,
    disabled: !canManage,
    saveLabel: t('emailTemplates.edit.save'),
    discardLabel: t('emailTemplates.edit.discard'),
    countSuffix,
    meta: (
      <>
        · {sync.stale ? t('realtime:stale.saveBlocked') : t('emailTemplates.edit.saveMeta')}
        {errorCount > 0 ? (
          <>
            {' · '}
            <span className="ui-status-text--danger">
              {t('emailTemplates.edit.errorCount', { count: errorCount })}
            </span>
          </>
        ) : null}
      </>
    ),
  })

  useEffect(() => {
    const todo = pending.current
    if (mode === 'code' && todo) {
      pending.current = null
      if (todo.insert) {
        editor.current?.insert(todo.insert)
      }
      if (todo.jump) {
        editor.current?.jumpTo(todo.jump)
      }
    }
  }, [mode])

  const insertVariable = (variable: string) => {
    const token = `{{${variable}}}`
    if (mode === 'code') {
      editor.current?.insert(token)
      return
    }
    pending.current = { insert: token }
    setMode('code')
  }

  const jumpTo = (line: number) => {
    if (mode === 'code') {
      editor.current?.jumpTo(line)
      return
    }
    pending.current = { jump: line }
    setMode('code')
  }

  const switchLanguage = (value: TemplateLanguage) => {
    setLanguage(value)
  }

  const download = () => {
    const blob = new Blob([html], { type: 'text/html;charset=utf-8' })
    const url = URL.createObjectURL(blob)
    const link = document.createElement('a')
    link.href = url
    link.download = `${templateKey}.${language}.html`
    document.body.appendChild(link)
    link.click()
    link.remove()
    URL.revokeObjectURL(url)
  }

  const sendTest = async () => {
    setSending(true)
    try {
      const result = await test.mutateAsync({ key: templateKey, language, data: { fields: current } })
      toast.show({
        tone: 'success',
        title: t('emailTemplates.edit.testSent', { email: result.data.data?.sentTo ?? '' }),
        text: t('emailTemplates.edit.testSentText', {
          language: langName(language),
          prefix: TEST_PREFIX[language],
        }),
      })
    } catch (error) {
      toast.show({
        tone: 'danger',
        title:
          error instanceof ApiError
            ? errorText(error.code, error.message)
            : t('emailTemplates.edit.testFailed'),
      })
    } finally {
      setSending(false)
    }
  }

  const sample = (view.sample ?? {}) as Record<string, string>
  const customizedLanguages = LANGUAGES.filter((value) => languageOf(detail, value).customized)
  const kb = new Intl.NumberFormat(i18n.language, { minimumFractionDigits: 1, maximumFractionDigits: 1 })
  const sizeText = `${kb.format(utf8Bytes(html) / 1024)} KB / ${MAX_HTML_BYTES / 1024} KB`

  const lineField = (def: FieldDef) => {
    const id = `tpl-${def.name}`
    const value = current[def.name] ?? ''
    const issue = activeIssues.find((item) => item.field === def.name)
    const message = issueText(issue)
    const limit = def.limit ?? undefined
    const dirty = value !== (saved[language][def.name] ?? '')
    const label = (
      <label className="ui-label" htmlFor={id}>
        {fieldLabel(def.name)}
        {def.required ? <span className="ui-label__req">*</span> : null}
      </label>
    )
    return (
      <div key={def.name} className={cn('ui-field', dirty && 'is-dirty')}>
        {limit !== undefined ? (
          <div className="ui-field__top">
            {label}
            <span className="ui-field__count">
              {value.length}/{limit}
            </span>
          </div>
        ) : (
          label
        )}
        <Input
          id={id}
          value={value}
          invalid={Boolean(issue)}
          disabled={!canManage}
          aria-describedby={message ? `${id}-e` : undefined}
          onChange={(event) => setField(def.name, event.target.value)}
        />
        {message ? (
          <span id={`${id}-e`} className="ui-help ui-help--error" role="alert">
            {message}
          </span>
        ) : null}
        <ConflictHint conflict={sync.conflictFor(`${language}.${def.name}`)} />
      </div>
    )
  }

  return (
    <Page>
      <div className="ui-page-head ui-page-head--top">
        <AppLink
          to="/admin/settings/email-templates"
          className="ui-btn ui-btn--secondary ui-btn--icon"
          aria-label={t('emailTemplates.edit.back')}
        >
          <IconChevronLeft />
        </AppLink>
        <div>
          <div className="ui-title-row">
            <h1 className="ui-page-title">{name}</h1>
            <ContentBadge languages={customizedLanguages} />
          </div>
          <p className="ui-page-desc">
            {t('emailTemplates.edit.desc', {
              when: t(`emailTemplates.items.${templateKey}.when`, { defaultValue: '' }),
              to: t(`emailTemplates.items.${templateKey}.to`, { defaultValue: '' }),
            })}
          </p>
          {detail.updatedAt ? (
            <p className="ui-meta">
              {t('emailTemplates.edit.lastEdit', {
                who: detail.updatedBy ?? '—',
                when: formatRelative(detail.updatedAt),
              })}
            </p>
          ) : null}
        </div>
        <div className="ui-toolbar ui-spacer">
          {canManage ? (
            <Button loading={sending} onClick={() => void sendTest()}>
              <IconSend />
              {t('emailTemplates.edit.sendTest')}
            </Button>
          ) : null}
          <Menu
            label={t('emailTemplates.edit.menu')}
            wide
            trigger={
              <Button icon aria-label={t('emailTemplates.edit.more')} aria-haspopup="menu">
                <IconMore />
              </Button>
            }
          >
            {canSeeAudit ? (
              <MenuItem
                icon={<IconActivity />}
                onSelect={() => {
                  void navigate({ to: '/admin/audit', search: { q: 'EmailTemplate' } as never })
                }}
              >
                {t('emailTemplates.edit.history')}
              </MenuItem>
            ) : null}
            <MenuItem icon={<IconDownload />} onSelect={download}>
              {t('emailTemplates.edit.download')}
            </MenuItem>
            {canManage ? <MenuSeparator /> : null}
            {canManage ? (
              <MenuItem icon={<IconRestore />} onSelect={() => setRestoreOpen(true)}>
                {t('emailTemplates.edit.restore')}
              </MenuItem>
            ) : null}
          </Menu>
        </div>
      </div>

      {sync.stale ? <StaleAlert stale={sync.stale} what="emailTemplate" onLoad={sync.load} /> : null}

      <div className="ui-tpl ui-tpl--html">
        <div className="ui-tpl__main">
          <Segmented
            mode="tabs"
            label={t('emailTemplates.edit.languages')}
            value={language}
            onChange={switchLanguage}
            items={LANGUAGES.map((value) => ({ value, label: langName(value) }))}
          />
          <div className="ui-grid ui-grid--2">{lineDefs.map((def) => lineField(def))}</div>
          <div className="ui-tpl__bar">
            <Segmented
              label={t('emailTemplates.edit.mode')}
              value={mode}
              onChange={setMode}
              items={[
                {
                  value: 'code',
                  label: (
                    <>
                      <IconCode />
                      {t('emailTemplates.edit.code')}
                    </>
                  ),
                },
                {
                  value: 'preview',
                  label: (
                    <>
                      <IconEye />
                      {t('emailTemplates.preview.label')}
                    </>
                  ),
                },
              ]}
            />
            {mode === 'preview' ? (
              <Segmented
                label={t('emailTemplates.preview.size')}
                value={size}
                onChange={setSize}
                items={[
                  {
                    value: 'desktop',
                    label: (
                      <>
                        <IconMonitor />
                        {t('emailTemplates.preview.desktop')}
                      </>
                    ),
                  },
                  {
                    value: 'mobile',
                    label: (
                      <>
                        <IconPhone />
                        {t('emailTemplates.preview.mobile')}
                      </>
                    ),
                  },
                ]}
              />
            ) : null}
            <span className="ui-meta ui-spacer">
              {mode === 'preview' ? `${t('emailTemplates.preview.sample')} · ` : ''}
              {sizeText}
            </span>
          </div>

          {htmlIssues.length > 0 ? (
            <div className="ui-alert ui-alert--danger" role="alert">
              <IconAlertCircle />
              <div>
                <div className="ui-alert__title">
                  {t('emailTemplates.edit.issuesTitle', { count: htmlIssues.length })}
                </div>
                <ul className="ui-code-issues ui-alert__text">
                  {htmlIssues.map((issue, index) => (
                    <li key={`${issue.code}-${issue.line ?? 0}-${index}`}>
                      {issue.line ? (
                        <>
                          <a
                            href="#"
                            className="ui-link"
                            title={t('emailTemplates.edit.jump')}
                            onClick={(event) => {
                              event.preventDefault()
                              jumpTo(issue.line ?? 1)
                            }}
                          >
                            {t('emailTemplates.edit.error.line', { line: issue.line })}
                          </a>
                          :{' '}
                        </>
                      ) : null}
                      {withCode(issueText(issue) ?? '')}
                    </li>
                  ))}
                </ul>
              </div>
            </div>
          ) : null}

          <ConflictHint conflict={sync.conflictFor(`${language}.${HTML_FIELD}`) ? { theirs: {} } : null} />

          {mode === 'code' ? (
            <HtmlEditor
              key={language}
              ref={editor}
              id="tpl-html"
              value={html}
              onChange={(value) => setField(HTML_FIELD, value)}
              label={t('emailTemplates.edit.htmlLabel')}
              errorLines={htmlIssues.flatMap((item) => (item.line ? [item.line] : []))}
              readOnly={!canManage}
            />
          ) : (
            <div
              className={cn(
                'ui-preview-frame ui-preview-frame--full',
                size === 'mobile' && 'ui-preview-frame--mobile',
              )}
            >
              <dl className="ui-mail-meta ui-preview-frame__meta">
                <dt>{t('emailTemplates.mail.subject', { lng: language })}</dt>
                <dd>{fillPlain(current.subject ?? '', sample)}</dd>
                <dt>{t('emailTemplates.mail.preheader', { lng: language })}</dt>
                <dd>{fillPlain(current.preheader ?? '', sample)}</dd>
              </dl>
              <HtmlPreview
                title={t('emailTemplates.preview.frame')}
                mobile={size === 'mobile'}
                document={previewDocument(html, sample, detail.rawVariables ?? [])}
              />
            </div>
          )}
        </div>

        <aside className="ui-tpl__aside">
          {required.length > 0 ? (
            <div className="ui-field" role="group" aria-labelledby="tpl-required">
              <span className="ui-label" id="tpl-required">
                {t('emailTemplates.edit.required')}
              </span>
              <ul className="ui-checklist">
                {required.map((variable) => {
                  const present = new RegExp(`\\{\\{\\s*${variable}\\s*\\}\\}`).test(html)
                  const description = t(`emailTemplates.vars.${variable}`, { defaultValue: '' })
                  return (
                    <li key={variable} className={present ? 'is-ok' : undefined}>
                      {present ? <IconCheckCircle /> : <IconXCircle />}
                      <span>
                        <code className="ui-mono">{`{{${variable}}}`}</code>
                        {description ? ` · ${description}` : ''}
                      </span>
                    </li>
                  )
                })}
              </ul>
            </div>
          ) : null}
          <div className="ui-field" role="group" aria-labelledby="tpl-variables">
            <span className="ui-label" id="tpl-variables">
              {t('emailTemplates.edit.variables')}
            </span>
            <div className="ui-var-list">
              {variables.map((variable) => (
                <button
                  key={variable}
                  type="button"
                  className="ui-var"
                  title={t('emailTemplates.edit.insert')}
                  disabled={!canManage}
                  onClick={() => insertVariable(variable)}
                >
                  {`{{${variable}}}`}
                </button>
              ))}
            </div>
          </div>
          <div className="ui-field">
            <span className="ui-label">{t('emailTemplates.edit.rules.title')}</span>
            <ul className="ui-tpl-system">
              {(['noScript', 'inline', 'size'] as const).map((rule) => (
                <li key={rule}>
                  <IconLock />
                  {t(`emailTemplates.edit.rules.${rule}`)}
                </li>
              ))}
            </ul>
          </div>
        </aside>
      </div>

      {unsaved.bar}
      <RestoreDialog
        open={restoreOpen}
        onOpenChange={setRestoreOpen}
        templateKey={templateKey}
        name={name}
        language={language}
        customized={customizedLanguages}
        langName={langName}
        version={sync.version}
        onDone={() => {
          setServerIssues(null)
          sync.accept()
        }}
      />
    </Page>
  )
}

function RestoreDialog({
  open,
  onOpenChange,
  templateKey,
  name,
  language,
  customized,
  langName,
  version,
  onDone,
}: {
  version: number | undefined
  open: boolean
  onOpenChange: (open: boolean) => void
  templateKey: string
  name: string
  language: TemplateLanguage
  customized: TemplateLanguage[]
  langName: (value: TemplateLanguage) => string
  onDone: () => void
}) {
  const { t } = useTranslation('admin')
  const toast = useToast()
  const queryClient = useQueryClient()
  const restore = usePostApiEmailTemplatesKeyRestore()
  const other: TemplateLanguage = language === 'vi' ? 'en' : 'vi'
  const selfCustom = customized.includes(language)
  const otherCustom = customized.includes(other)

  let description = t('emailTemplates.restore.descOtherDefault', {
    language: langName(language),
    other: langName(other),
  })
  if (!selfCustom) {
    description = t('emailTemplates.restore.descSelfDefault', { language: langName(language) })
  } else if (otherCustom) {
    description = t('emailTemplates.restore.descOtherCustom', {
      language: langName(language),
      other: langName(other),
    })
  }

  const confirm = async () => {
    try {
      await restore.mutateAsync({ key: templateKey, data: { languages: [language], version } })
      await queryClient.invalidateQueries({
        predicate: (q) =>
          typeof q.queryKey[0] === 'string' && q.queryKey[0].startsWith('/api/email-templates'),
      })
      toast.show({ tone: 'success', title: t('emailTemplates.restore.done') })
      onDone()
      onOpenChange(false)
    } catch (error) {
      await queryClient.invalidateQueries({
        predicate: (q) =>
          typeof q.queryKey[0] === 'string' && q.queryKey[0].startsWith('/api/email-templates'),
      })
      toast.show({
        tone: 'danger',
        title:
          error instanceof ApiError
            ? errorText(error.code, error.message)
            : t('emailTemplates.restore.failed'),
      })
    }
  }

  return (
    <Dialog
      open={open}
      onOpenChange={onOpenChange}
      title={t('emailTemplates.restore.title', { name })}
      description={description}
      icon={<IconRestore />}
      iconTone="warning"
      footer={
        <>
          <Button onClick={() => onOpenChange(false)}>{t('emailTemplates.restore.cancel')}</Button>
          <Button
            variant="primary"
            loading={restore.isPending}
            disabled={!selfCustom}
            onClick={() => void confirm()}
          >
            {t('emailTemplates.restore.confirm', { language: langName(language) })}
          </Button>
        </>
      }
    >
      {null}
    </Dialog>
  )
}
