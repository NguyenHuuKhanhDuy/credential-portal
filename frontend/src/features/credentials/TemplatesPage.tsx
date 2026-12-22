import { useNavigate } from '@tanstack/react-router'
import { useState } from 'react'
import { Trans, useTranslation } from 'react-i18next'
import {
  deleteApiCredentialsTemplatesId,
  postApiCredentialsTemplates,
  useGetApiCredentialsTemplates,
} from '@/shared/api/generated/endpoints/credential-setup/credential-setup'
import type { TemplateDto } from '@/shared/api/generated/models'
import { hasPermission, useAuth } from '@/shared/auth/authStore'
import { AppLink } from '@/shared/lib/AppLink'
import { fold } from '@/shared/lib/fold'
import { Badge, Button, Input, Segmented, Skeleton } from '@/shared/ui/controls'
import { Table, TableWrap, Th } from '@/shared/ui/data'
import { EmptyState, Pager, PagerBar, useToast } from '@/shared/ui/feedback'
import {
  IconCopy,
  IconEdit,
  IconKey,
  IconMore,
  IconPlus,
  IconSearch,
  IconSearchOff,
  IconSend,
  IconTrash,
} from '@/shared/ui/icons'
import { Page, PageHead, Toolbar } from '@/shared/ui/layout'
import { ConfirmDialog, Menu, MenuItem, MenuSeparator } from '@/shared/ui/overlays'
import { errorText, fullDate, refreshCredentials } from './common'
import { useCredentialOptions } from './options'
import { usableFor } from './TemplatePicker'

const PAGE_SIZE = 10
type Use = 'all' | 'requests' | 'shares'

export function TemplatesPage() {
  const { t } = useTranslation('credentials')
  const me = useAuth().me
  const navigate = useNavigate()
  const toast = useToast()
  const { timeZone } = useCredentialOptions()
  const query = useGetApiCredentialsTemplates()
  const [use, setUse] = useState<Use>('all')
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const [removing, setRemoving] = useState<TemplateDto | null>(null)
  const [busy, setBusy] = useState(false)

  const all = query.data?.data.data ?? []
  const inUse = (kind: Use) => (kind === 'all' ? all : all.filter((x) => usableFor(x, kind)))
  const found = inUse(use).filter((x) => fold(x.name ?? '').includes(fold(search.trim())))
  const totalPages = Math.max(1, Math.ceil(found.length / PAGE_SIZE))
  const current = Math.min(page, totalPages)
  const rows = found.slice((current - 1) * PAGE_SIZE, current * PAGE_SIZE)

  const open = (id: string) => void navigate({ to: `/admin/credentials/templates/${id}` })
  const createLink = (kind: 'requests' | 'shares', id: string) =>
    void navigate({ to: `/admin/credentials/${kind}/new`, search: { template: id } as never })

  const run = async (call: () => Promise<unknown>, done: string) => {
    setBusy(true)
    try {
      await call()
      await refreshCredentials()
      toast.show({ tone: 'success', title: done })
      setRemoving(null)
    } catch (error) {
      toast.show({ tone: 'danger', title: t('actions.failed'), text: errorText(error) })
    } finally {
      setBusy(false)
    }
  }

  const duplicate = (template: TemplateDto) =>
    void run(
      () =>
        postApiCredentialsTemplates({
          name: t('templates.copyName', { name: template.name }),
          description: template.description,
          usedFor: template.usedFor,
          fields: template.fields,
        }),
      t('templates.duplicated'),
    )

  const createButton = (
    <Button variant="primary" onClick={() => void navigate({ to: '/admin/credentials/templates/new' })}>
      <IconPlus />
      {t('templates.create')}
    </Button>
  )

  const badge = (template: TemplateDto) =>
    t(
      `templates.${template.usedFor === 'Both' ? 'both' : template.usedFor === 'Share' ? 'share' : 'request'}`,
    )

  return (
    <Page>
      <PageHead title={t('templates.title')} desc={t('templates.desc')} actions={createButton} />

      {!query.isPending && all.length === 0 ? (
        <TableWrap>
          <EmptyState
            icon={<IconKey />}
            title={t('templates.emptyTitle')}
            text={t('templates.emptyText')}
            actions={createButton}
          />
        </TableWrap>
      ) : (
        <>
          <Toolbar>
            <Segmented
              label={t('templates.filterByUse')}
              value={use}
              onChange={(value) => {
                setUse(value)
                setPage(1)
              }}
              items={[
                { value: 'all', label: t('templates.all'), count: all.length },
                { value: 'requests', label: t('templates.request'), count: inUse('requests').length },
                { value: 'shares', label: t('templates.share'), count: inUse('shares').length },
              ]}
            />
            <span className="ui-input-wrap ui-search ui-spacer">
              <IconSearch />
              <Input
                type="search"
                aria-label={t('templates.searchLabel')}
                placeholder={t('templates.searchPlaceholder')}
                value={search}
                onChange={(e) => {
                  setSearch(e.target.value)
                  setPage(1)
                }}
              />
            </span>
          </Toolbar>

          <TableWrap>
            <Table>
              <thead>
                <tr>
                  <Th width={44}>{t('templates.cols.name')}</Th>
                  <Th num width={10}>
                    {t('templates.cols.fields')}
                  </Th>
                  <Th width={14}>{t('templates.cols.usedFor')}</Th>
                  <Th num width={10}>
                    {t('templates.cols.uses')}
                  </Th>
                  <Th width={16}>{t('templates.cols.updated')}</Th>
                  <Th width={6}>
                    <span className="ui-sr-only">{t('list.cols.actions')}</span>
                  </Th>
                </tr>
              </thead>
              <tbody>
                {query.isPending ? (
                  <tr>
                    <td colSpan={6}>
                      <Skeleton />
                    </td>
                  </tr>
                ) : (
                  rows.map((template) => {
                    const id = template.id ?? ''
                    const name = template.name ?? ''
                    return (
                      <tr key={id}>
                        <th scope="row">
                          <div className="ui-cell-user__name">
                            <AppLink to={`/admin/credentials/templates/${id}`} className="ui-cell-link">
                              {name}
                            </AppLink>
                          </div>
                          <div className="ui-cell-user__sub">
                            {(template.fields ?? []).map((f) => f.label).join(', ')}
                          </div>
                        </th>
                        <td className="ui-num">{template.fields?.length ?? 0}</td>
                        <td>
                          <Badge>{badge(template)}</Badge>
                        </td>
                        <td className="ui-num">{template.uses}</td>
                        <td>
                          <span className="ui-muted">{fullDate(template.updatedAt ?? '', timeZone)}</span>
                        </td>
                        <td>
                          <Menu
                            wide
                            label={t('templates.rowActions', { name })}
                            trigger={
                              <Button
                                variant="ghost"
                                size="sm"
                                icon
                                aria-label={t('templates.rowActions', { name })}
                              >
                                <IconMore />
                              </Button>
                            }
                          >
                            <MenuItem icon={<IconEdit />} onSelect={() => open(id)}>
                              {t('templates.edit')}
                            </MenuItem>
                            <MenuItem icon={<IconCopy />} onSelect={() => duplicate(template)}>
                              {t('templates.duplicate')}
                            </MenuItem>
                            {usableFor(template, 'requests') &&
                            hasPermission(me, 'credential_requests.manage') ? (
                              <MenuItem icon={<IconPlus />} onSelect={() => createLink('requests', id)}>
                                {t('templates.newRequest')}
                              </MenuItem>
                            ) : null}
                            {usableFor(template, 'shares') &&
                            hasPermission(me, 'credential_shares.manage') ? (
                              <MenuItem icon={<IconSend />} onSelect={() => createLink('shares', id)}>
                                {t('templates.newShare')}
                              </MenuItem>
                            ) : null}
                            <MenuSeparator />
                            <MenuItem danger icon={<IconTrash />} onSelect={() => setRemoving(template)}>
                              {t('templates.remove')}
                            </MenuItem>
                          </Menu>
                        </td>
                      </tr>
                    )
                  })
                )}
              </tbody>
            </Table>
            {!query.isPending && rows.length === 0 ? (
              <EmptyState icon={<IconSearchOff />} title={t('templates.noMatch')} />
            ) : null}
          </TableWrap>

          {rows.length > 0 ? (
            <PagerBar
              summary={
                <Trans
                  t={t}
                  i18nKey="templates.showing"
                  values={{
                    from: (current - 1) * PAGE_SIZE + 1,
                    to: (current - 1) * PAGE_SIZE + rows.length,
                    total: found.length,
                  }}
                  components={{ 1: <strong />, 3: <strong /> }}
                />
              }
            >
              <Pager
                page={current}
                totalPages={totalPages}
                onPage={setPage}
                labels={{ nav: t('pager.nav'), prev: t('pager.prev'), next: t('pager.next') }}
              />
            </PagerBar>
          ) : null}
        </>
      )}

      {removing ? (
        <ConfirmDialog
          open
          onOpenChange={(value) => !value && setRemoving(null)}
          title={t('templates.removeTitle', { name: removing.name })}
          description={t('templates.removeDesc')}
          icon={<IconTrash />}
          iconTone="danger"
          cancelLabel={t('pick.cancel')}
          confirmLabel={t('templates.removeConfirm')}
          danger
          loading={busy}
          onConfirm={() =>
            void run(() => deleteApiCredentialsTemplatesId(removing.id ?? ''), t('templates.removed'))
          }
        />
      ) : null}
    </Page>
  )
}
