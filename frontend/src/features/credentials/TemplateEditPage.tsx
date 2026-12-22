import { useNavigate, useParams } from '@tanstack/react-router'
import { useId, useState } from 'react'
import { useTranslation } from 'react-i18next'
import {
  deleteApiCredentialsTemplatesId,
  postApiCredentialsTemplates,
  putApiCredentialsTemplatesId,
  useGetApiCredentialsTemplatesId,
} from '@/shared/api/generated/endpoints/credential-setup/credential-setup'
import type { CredentialTemplateUsage, TemplateDto } from '@/shared/api/generated/models'
import { ApiError } from '@/shared/api/errors'
import { useDetailCrumb } from '@/app/detailCrumb'
import { hasPermission, useAuth } from '@/shared/auth/authStore'
import { Badge, Button, Field, Input, Skeleton, Textarea } from '@/shared/ui/controls'
import { EmptyState, useToast } from '@/shared/ui/feedback'
import { IconCopy, IconMore, IconPlus, IconSearchOff, IconSend, IconTrash } from '@/shared/ui/icons'
import { Card, Page } from '@/shared/ui/layout'
import { ListSelect } from '@/shared/ui/listbox'
import { ConfirmDialog, Menu, MenuItem, MenuSeparator } from '@/shared/ui/overlays'
import { collectChanges, diffField, useUnsavedChanges } from '@/shared/ui/UnsavedBar'
import { BackHead } from './BackHead'
import { errorText, fullDate, refreshCredentials } from './common'
import { FieldBuilder } from './FieldBuilder'
import { checkFields, fromSpec, serverErrors, toSpec, type DraftField, type FieldErrors } from './fields'
import { useCredentialOptions } from './options'
import { usableFor } from './TemplatePicker'

const LIST = '/admin/credentials/templates'

export function NewTemplatePage() {
  return <Editor key="new" />
}

export function TemplateEditPage() {
  const { t } = useTranslation('credentials')
  const { templateId } = useParams({ strict: false }) as { templateId: string }
  const query = useGetApiCredentialsTemplatesId(templateId)
  const template = query.data?.data.data
  if (query.isError) {
    return (
      <Page>
        <EmptyState icon={<IconSearchOff />} title={t('templates.noMatch')} />
      </Page>
    )
  }
  if (!template) {
    return (
      <Page>
        <Skeleton />
      </Page>
    )
  }
  return <Editor key={`${template.id}:${template.updatedAt}`} template={template} />
}

type Form = { name: string; description: string; usedFor: CredentialTemplateUsage; fields: DraftField[] }

const formOf = (template: TemplateDto | undefined): Form => ({
  name: template?.name ?? '',
  description: template?.description ?? '',
  usedFor: template?.usedFor ?? 'Both',
  fields: (template?.fields ?? []).map(fromSpec),
})

function Editor({ template }: { template?: TemplateDto }) {
  const { t } = useTranslation('credentials')
  const me = useAuth().me
  const navigate = useNavigate()
  const toast = useToast()
  const { settings, timeZone } = useCredentialOptions()
  const [base] = useState(() => formOf(template))
  const [form, setForm] = useState(base)
  const [openId, setOpenId] = useState<string | null>(null)
  const [errors, setErrors] = useState<Record<string, FieldErrors>>({})
  const [nameError, setNameError] = useState<string>()
  const [saving, setSaving] = useState(false)
  const [removing, setRemoving] = useState(false)
  const usedForLabel = useId()
  const title = template ? (template.name ?? '') : t('templates.newTitle')

  useDetailCrumb(title, LIST, t('templates.title'))

  const usage: Record<CredentialTemplateUsage, string> = {
    Both: t('templates.both'),
    Request: t('templates.request'),
    Share: t('templates.share'),
  }
  const changes = collectChanges([
    diffField('template-name', t('templates.name'), base.name, form.name),
    diffField('template-description', t('templates.description'), base.description, form.description),
    diffField(
      'template-usage',
      t('templates.usedFor'),
      base.usedFor,
      form.usedFor,
      (v) => usage[v as CredentialTemplateUsage],
    ),
    diffField(
      'template-fields',
      t('templates.fieldsChange'),
      base.fields.map(toSpec),
      form.fields.map(toSpec),
      (v) => t('builder.count', { count: (v as unknown[]).length }),
    ),
  ])

  const discard = () => {
    setForm(base)
    setErrors({})
    setNameError(undefined)
    setOpenId(null)
  }

  const save = async (): Promise<boolean> => {
    const found = checkFields(form.fields, t)
    const noName = form.name.trim() ? undefined : t('errors.required', { name: t('templates.name') })
    setErrors(found)
    setNameError(noName)
    if (noName || form.fields.length === 0 || Object.keys(found).length > 0) {
      if (form.fields.length === 0) {
        toast.show({ tone: 'danger', title: t('errors.noFields') })
      }
      return false
    }
    setSaving(true)
    try {
      const body = {
        name: form.name.trim(),
        description: form.description.trim() || null,
        usedFor: form.usedFor,
        fields: form.fields.map(toSpec),
      }
      const result = template
        ? await putApiCredentialsTemplatesId(template.id ?? '', body)
        : await postApiCredentialsTemplates(body)
      await refreshCredentials()
      toast.show({ tone: 'success', title: t('templates.saved') })
      if (!template) {
        await navigate({
          to: `${LIST}/${result.data.data?.id}`,
          replace: true,
          ignoreBlocker: true,
        })
      }
      return true
    } catch (error) {
      if (error instanceof ApiError && error.errors?.length) {
        const server = serverErrors(error.errors, form.fields)
        setErrors(server.byField)
        setNameError(server.rest.find((x) => x.field === 'name')?.message)
      }
      toast.show({ tone: 'danger', title: t('templates.saveFailed'), text: errorText(error) })
      return false
    } finally {
      setSaving(false)
    }
  }

  const unsaved = useUnsavedChanges({
    changes,
    onSave: save,
    onDiscard: discard,
    saving,
    meta: t('templates.appliesLater'),
    saveLabel: t('templates.save'),
    discardLabel: t('templates.discard'),
  })

  const remove = async () => {
    setSaving(true)
    try {
      await deleteApiCredentialsTemplatesId(template?.id ?? '')
      await refreshCredentials()
      toast.show({ tone: 'success', title: t('templates.removed') })
      await navigate({ to: LIST, ignoreBlocker: true })
    } catch (error) {
      toast.show({ tone: 'danger', title: t('actions.failed'), text: errorText(error) })
      setSaving(false)
    }
  }

  const createLink = (kind: 'requests' | 'shares') =>
    void navigate({ to: `/admin/credentials/${kind}/new`, search: { template: template?.id } as never })

  const menu = template ? (
    <Menu
      wide
      label={t('templates.more')}
      trigger={
        <Button variant="secondary" icon aria-label={t('templates.more')}>
          <IconMore />
        </Button>
      }
    >
      <MenuItem
        icon={<IconCopy />}
        onSelect={() =>
          void postApiCredentialsTemplates({
            name: t('templates.copyName', { name: template.name }),
            description: template.description,
            usedFor: template.usedFor,
            fields: template.fields,
          })
            .then(async (result) => {
              await refreshCredentials()
              toast.show({ tone: 'success', title: t('templates.duplicated') })
              await navigate({ to: `${LIST}/${result.data.data?.id}` })
            })
            .catch((error: unknown) =>
              toast.show({ tone: 'danger', title: t('actions.failed'), text: errorText(error) }),
            )
        }
      >
        {t('templates.duplicate')}
      </MenuItem>
      {usableFor(template, 'requests') && hasPermission(me, 'credential_requests.manage') ? (
        <MenuItem icon={<IconPlus />} onSelect={() => createLink('requests')}>
          {t('templates.newRequest')}
        </MenuItem>
      ) : null}
      {usableFor(template, 'shares') && hasPermission(me, 'credential_shares.manage') ? (
        <MenuItem icon={<IconSend />} onSelect={() => createLink('shares')}>
          {t('templates.newShare')}
        </MenuItem>
      ) : null}
      <MenuSeparator />
      <MenuItem danger icon={<IconTrash />} onSelect={() => setRemoving(true)}>
        {t('templates.remove')}
      </MenuItem>
    </Menu>
  ) : null

  return (
    <Page split>
      <BackHead to={LIST} label={t('templates.back')} actions={menu}>
        <h1 className="ui-page-title">{title}</h1>
        {template ? (
          <p className="ui-meta">
            {t('templates.updated', {
              date: fullDate(template.updatedAt ?? '', timeZone),
              name: template.updatedByName ?? '',
            })}
          </p>
        ) : null}
      </BackHead>

      <div className="ui-tpl ui-tpl--html">
        <div className="ui-tpl__main">
          <Card
            title={t('templates.fieldsTitle')}
            actions={<Badge>{t('builder.count', { count: form.fields.length })}</Badge>}
          >
            <FieldBuilder
              fields={form.fields}
              onChange={(fields) => setForm((f) => ({ ...f, fields }))}
              errors={errors}
              openId={openId}
              onOpenId={setOpenId}
              settings={settings}
            />
          </Card>
        </div>
        <aside className="ui-tpl__aside" tabIndex={0} aria-label={t('templates.info')}>
          <Card title={t('templates.info')}>
            <div className="ui-stack">
              <Field label={t('templates.name')} required error={nameError}>
                {({ id, describedBy, invalid }) => (
                  <Input
                    id={id}
                    aria-describedby={describedBy}
                    invalid={invalid}
                    maxLength={200}
                    value={form.name}
                    onChange={(e) => {
                      setForm((f) => ({ ...f, name: e.target.value }))
                      setNameError(undefined)
                    }}
                  />
                )}
              </Field>
              <Field label={t('templates.description')}>
                {({ id }) => (
                  <Textarea
                    id={id}
                    rows={2}
                    maxLength={500}
                    value={form.description}
                    onChange={(e) => setForm((f) => ({ ...f, description: e.target.value }))}
                  />
                )}
              </Field>
              <div className="ui-field">
                <span className="ui-label" id={usedForLabel}>
                  {t('templates.usedFor')}
                </span>
                <ListSelect
                  labelledBy={usedForLabel}
                  value={form.usedFor}
                  onChange={(value) => setForm((f) => ({ ...f, usedFor: value as CredentialTemplateUsage }))}
                  options={(['Both', 'Request', 'Share'] as const).map((value) => ({
                    value,
                    title: usage[value],
                  }))}
                />
              </div>
            </div>
          </Card>
          {template ? (
            <Card title={t('templates.inUse')}>
              <p className="ui-meta">
                {template.uses ? t('templates.inUseText', { count: template.uses }) : t('templates.unused')}
              </p>
            </Card>
          ) : null}
        </aside>
      </div>

      {unsaved.bar}

      {removing && template ? (
        <ConfirmDialog
          open
          onOpenChange={setRemoving}
          title={t('templates.removeTitle', { name: template.name })}
          description={t('templates.removeDesc')}
          icon={<IconTrash />}
          iconTone="danger"
          cancelLabel={t('pick.cancel')}
          confirmLabel={t('templates.removeConfirm')}
          danger
          loading={saving}
          onConfirm={() => void remove()}
        />
      ) : null}
    </Page>
  )
}
