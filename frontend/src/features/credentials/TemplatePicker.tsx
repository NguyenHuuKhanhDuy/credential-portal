import { useState, type KeyboardEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { useGetApiCredentialsTemplates } from '@/shared/api/generated/endpoints/credential-setup/credential-setup'
import type { TemplateDto } from '@/shared/api/generated/models'
import { hasPermission, useAuth } from '@/shared/auth/authStore'
import { fold } from '@/shared/lib/fold'
import { Badge, Button, Input, Skeleton } from '@/shared/ui/controls'
import { EmptyState } from '@/shared/ui/feedback'
import { IconCopy, IconSearch, IconSearchOff } from '@/shared/ui/icons'
import { Dialog } from '@/shared/ui/overlays'
import type { Kind } from './common'
import { moveRadio, RadioCard } from './RadioCards'

export const usableFor = (template: TemplateDto, kind: Kind) =>
  template.usedFor === 'Both' || template.usedFor === (kind === 'requests' ? 'Request' : 'Share')

export function TemplatePicker({
  kind,
  onClose,
  onPick,
}: {
  kind: Kind
  onClose: () => void
  onPick: (template: TemplateDto) => void
}) {
  const { t } = useTranslation('credentials')
  const me = useAuth().me
  const query = useGetApiCredentialsTemplates()
  const [search, setSearch] = useState('')
  const [chosen, setChosen] = useState<string>()
  const all = (query.data?.data.data ?? []).filter((x) => usableFor(x, kind))
  const needle = fold(search.trim())
  const found = all.filter(
    (x) =>
      !needle ||
      fold(x.name ?? '').includes(needle) ||
      (x.fields ?? []).some((f) => fold(f.label ?? '').includes(needle)),
  )
  const recent = found
    .filter((x) => x.recentlyUsedAt)
    .sort((a, b) => (b.recentlyUsedAt ?? '').localeCompare(a.recentlyUsedAt ?? ''))
    .slice(0, 3)
  const others = found.filter((x) => !recent.includes(x))
  const ordered = [...recent, ...others]
  const selected = ordered.find((x) => x.id === chosen) ?? ordered[0]
  const what = t(kind === 'requests' ? 'pick.kindRequest' : 'pick.kindShare')

  const confirm = () => {
    if (selected) {
      onPick(selected)
    }
  }

  const keys = (event: KeyboardEvent<HTMLDivElement>) => {
    if (event.key === 'Enter') {
      event.preventDefault()
      confirm()
      return
    }
    moveRadio(event)
  }

  const option = (template: TemplateDto) => (
    <RadioCard
      key={template.id}
      title={template.name}
      sub={t('pick.sub', {
        count: template.fields?.length ?? 0,
        labels: (template.fields ?? []).map((f) => f.label).join(', '),
      })}
      checked={template.id === selected?.id}
      onSelect={() => setChosen(template.id)}
    />
  )

  return (
    <Dialog
      open
      onOpenChange={(open) => !open && onClose()}
      size="md"
      title={t('pick.title')}
      description={t('pick.desc')}
      icon={<IconCopy />}
      iconTone="primary"
      footer={
        <>
          {ordered.length > 0 ? <span className="ui-meta">{t('pick.keys')}</span> : null}
          <Button variant="ghost" className="ui-spacer" onClick={onClose}>
            {t('pick.cancel')}
          </Button>
          <Button variant="primary" disabled={!selected} onClick={confirm}>
            {t('pick.use')}
          </Button>
        </>
      }
    >
      <span className="ui-input-wrap ui-search ui-search--block">
        <IconSearch />
        <Input
          type="search"
          aria-label={t('pick.searchLabel')}
          placeholder={t('pick.searchPlaceholder')}
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          onKeyDown={(e) => {
            if (e.key === 'Enter') {
              e.preventDefault()
              confirm()
            }
          }}
        />
      </span>
      {query.isPending ? (
        <Skeleton />
      ) : ordered.length === 0 ? (
        <EmptyState
          icon={<IconSearchOff />}
          title={
            all.length === 0
              ? t('pick.emptyTitle', { kind: what })
              : t('pick.noneTitle', { query: search.trim() })
          }
          text={all.length === 0 ? undefined : t('pick.noneText', { count: all.length, kind: what })}
          actions={
            <>
              {search ? (
                <Button variant="secondary" onClick={() => setSearch('')}>
                  {t('pick.clear')}
                </Button>
              ) : null}
              {hasPermission(me, 'credential_templates.manage') ? (
                <a
                  className="ui-btn ui-btn--ghost"
                  href="/admin/credentials/templates/new"
                  target="_blank"
                  rel="noreferrer"
                >
                  {t('pick.newTemplate')}
                </a>
              ) : null}
            </>
          }
        />
      ) : (
        <div className="ui-pick" role="radiogroup" aria-label={t('pick.group')} onKeyDown={keys}>
          {recent.length > 0 ? <p className="ui-pick__label">{t('pick.recent')}</p> : null}
          {recent.map(option)}
          {recent.length > 0 && others.length > 0 ? (
            <p className="ui-pick__label">
              {t('pick.others')} <Badge small>{others.length}</Badge>
            </p>
          ) : null}
          {others.map(option)}
        </div>
      )}
    </Dialog>
  )
}
