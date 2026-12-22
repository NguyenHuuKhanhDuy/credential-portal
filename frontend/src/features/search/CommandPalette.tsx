import { useNavigate } from '@tanstack/react-router'
import { Dialog as RDialog } from 'radix-ui'
import { useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { useGetApiSearch } from '@/shared/api/generated/endpoints/search/search'
import { hasPermission, useAuth } from '@/shared/auth/authStore'
import {
  IconBuilding,
  IconLock,
  IconPlus,
  IconSearch,
  IconShield,
  IconSliders,
  IconUser,
  IconWrench,
} from '@/shared/ui/icons'

const RECENT_KEY = 'portal.cmdk.recent'
const RECENT_MAX = 5

type Entry = { key: string; kind: string; label: string; meta?: string; path: string }

function readRecent(): Entry[] {
  try {
    const raw = localStorage.getItem(RECENT_KEY)
    return raw ? (JSON.parse(raw) as Entry[]) : []
  } catch {
    return []
  }
}

function writeRecent(entry: Entry): void {
  try {
    const next = [entry, ...readRecent().filter((item) => item.path !== entry.path)].slice(0, RECENT_MAX)
    localStorage.setItem(RECENT_KEY, JSON.stringify(next))
  } catch {
    // Recent items are a convenience only.
  }
}

function entryIcon(entry: Entry): ReactNode {
  if (entry.kind === 'users') {
    return <IconUser />
  }
  if (entry.kind === 'roles') {
    return <IconShield />
  }
  if (entry.kind === 'departments') {
    return <IconBuilding />
  }
  if (entry.kind === 'actions') {
    return <IconPlus />
  }
  if (entry.path.endsWith('/security')) {
    return <IconLock />
  }
  if (entry.path.endsWith('/maintenance')) {
    return <IconWrench />
  }
  if (entry.path.includes('/settings')) {
    return <IconSliders />
  }
  return <IconSearch />
}

function highlight(label: string, query: string): ReactNode {
  const needle = query.trim().toLowerCase()
  if (!needle) {
    return label
  }
  const at = label.toLowerCase().indexOf(needle)
  if (at < 0) {
    return label
  }
  return (
    <>
      {label.slice(0, at)}
      <mark>{label.slice(at, at + needle.length)}</mark>
      {label.slice(at + needle.length)}
    </>
  )
}

/** Ctrl+K palette. Results come from the server, which already hides what the caller may not view. */
export function CommandPalette({
  open,
  onOpenChange,
}: {
  open: boolean
  onOpenChange: (open: boolean) => void
}) {
  const { t } = useTranslation('admin')
  return (
    <RDialog.Root open={open} onOpenChange={onOpenChange}>
      <RDialog.Portal>
        <RDialog.Overlay className="ui-overlay ui-overlay--top">
          <RDialog.Content className="ui-cmdk" aria-label={t('cmdk.title')} aria-describedby={undefined}>
            <RDialog.Title className="ui-sr-only">{t('cmdk.title')}</RDialog.Title>
            <PaletteBody onOpenChange={onOpenChange} />
          </RDialog.Content>
        </RDialog.Overlay>
      </RDialog.Portal>
    </RDialog.Root>
  )
}

function PaletteBody({ onOpenChange }: { onOpenChange: (open: boolean) => void }) {
  const { t } = useTranslation('admin')
  const { me } = useAuth()
  const navigate = useNavigate()
  const [query, setQuery] = useState('')
  const [debounced, setDebounced] = useState('')
  const [active, setActive] = useState(0)
  const [recent] = useState<Entry[]>(readRecent)
  const listRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    const handle = setTimeout(() => setDebounced(query.trim()), 150)
    return () => clearTimeout(handle)
  }, [query])

  const search = useGetApiSearch(
    { q: debounced },
    { query: { enabled: debounced.length > 0, retry: false, staleTime: 10_000 } },
  )

  const groups = useMemo(() => {
    if (debounced.length === 0) {
      const result: Array<{ title: string; items: Entry[] }> = []
      if (recent.length > 0) {
        result.push({ title: t('cmdk.recent'), items: recent })
      }
      const quick: Entry[] = []
      if (hasPermission(me, 'users.invite')) {
        quick.push({
          key: 'q-import',
          kind: 'actions',
          label: t('cmdk.quick.import_users'),
          path: '/admin/users/import',
        })
      }
      if (hasPermission(me, 'settings.manage')) {
        quick.push({
          key: 'q-maint',
          kind: 'actions',
          label: t('cmdk.quick.schedule_maintenance'),
          path: '/admin/settings/maintenance',
        })
      }
      if (quick.length > 0) {
        result.push({ title: t('cmdk.actions'), items: quick })
      }
      return result
    }
    return (search.data?.data.data?.groups ?? []).map((group) => ({
      title: t(`cmdk.groups.${group.kind ?? ''}`, { defaultValue: group.kind }),
      items: (group.items ?? []).map((item, index) => ({
        key: `${group.kind}-${item.id ?? index}-${item.path}`,
        kind: group.kind ?? '',
        label: item.label ?? '',
        meta: item.meta ?? undefined,
        path: item.path ?? '',
      })),
    }))
  }, [debounced, recent, search.data, me, t])

  const flat = groups.flatMap((group) => group.items)
  const safeActive = Math.min(active, Math.max(flat.length - 1, 0))

  useEffect(() => {
    listRef.current?.querySelector('[aria-selected="true"]')?.scrollIntoView?.({ block: 'nearest' })
  }, [safeActive, flat.length])

  const go = (entry: Entry) => {
    writeRecent(entry)
    onOpenChange(false)
    void navigate({ to: entry.path as never })
  }

  const onKeyDown = (event: React.KeyboardEvent) => {
    if (event.key === 'ArrowDown') {
      event.preventDefault()
      setActive(flat.length === 0 ? 0 : (safeActive + 1) % flat.length)
    } else if (event.key === 'ArrowUp') {
      event.preventDefault()
      setActive(flat.length === 0 ? 0 : (safeActive - 1 + flat.length) % flat.length)
    } else if (event.key === 'Enter') {
      const entry = flat[safeActive]
      if (entry) {
        event.preventDefault()
        go(entry)
      }
    }
  }

  const offsets = groups.reduce<number[]>((acc, _group, i) => {
    acc.push((acc[i - 1] ?? 0) + (groups[i - 1]?.items.length ?? 0))
    return acc
  }, [])

  const showEmpty = debounced.length > 0 && !search.isFetching && !search.isError && flat.length === 0

  return (
    <>
      <div className="ui-cmdk__input">
        <IconSearch />
        <input
          role="combobox"
          aria-expanded="true"
          aria-controls="cmdk-list"
          aria-activedescendant={flat[safeActive] ? `cmdk-${flat[safeActive].key}` : undefined}
          aria-label={t('cmdk.placeholder')}
          placeholder={t('cmdk.placeholder')}
          autoFocus
          value={query}
          onChange={(e) => {
            setQuery(e.target.value)
            setActive(0)
          }}
          onKeyDown={onKeyDown}
        />
        <kbd className="ui-kbd">Esc</kbd>
      </div>
      {showEmpty ? (
        <div className="ui-cmdk__empty" role="status">
          {t('cmdk.empty', { query: debounced })}
        </div>
      ) : (
        <div
          id="cmdk-list"
          ref={listRef}
          className="ui-cmdk__list"
          role="listbox"
          aria-label={t('cmdk.results')}
        >
          {search.isError ? (
            <div className="ui-cmdk__empty" role="status">
              {t('cmdk.failed')}
            </div>
          ) : null}
          {groups.map((group, groupIndex) => (
            <div key={group.title} role="presentation">
              <div className="ui-cmdk__group">{group.title}</div>
              {group.items.map((entry, itemIndex) => {
                const index = (offsets[groupIndex] ?? 0) + itemIndex
                return (
                  <a
                    key={entry.key}
                    id={`cmdk-${entry.key}`}
                    href={entry.path}
                    className="ui-cmdk__item"
                    role="option"
                    aria-selected={index === safeActive}
                    onMouseMove={() => setActive(index)}
                    onClick={(e) => {
                      e.preventDefault()
                      go(entry)
                    }}
                  >
                    {entryIcon(entry)}
                    <span className="ui-cmdk__label">{highlight(entry.label, debounced)}</span>
                    {entry.meta ? <span className="ui-cmdk__meta">{entry.meta}</span> : null}
                  </a>
                )
              })}
            </div>
          ))}
        </div>
      )}
      <div className="ui-cmdk__foot">
        <span>
          <kbd className="ui-kbd">↑</kbd>
          <kbd className="ui-kbd">↓</kbd>
          {t('cmdk.hintSelect')}
        </span>
        <span>
          <kbd className="ui-kbd">Enter</kbd>
          {t('cmdk.hintOpen')}
        </span>
        <span>
          <kbd className="ui-kbd">Esc</kbd>
          {t('cmdk.hintClose')}
        </span>
        <span className="ui-spacer">{t('cmdk.scope')}</span>
      </div>
    </>
  )
}
