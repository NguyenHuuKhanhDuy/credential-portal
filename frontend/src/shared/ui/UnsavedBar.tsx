import { useBlocker } from '@tanstack/react-router'
import { useEffect, useRef, useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { registerPendingWork } from '../lib/pendingWork'
import { Button } from './controls'
import { IconAlert, IconChevronUp } from './icons'
import { Dialog } from './overlays'

/** One edited field: the id of the element that holds it, its label and the old and new value as text. */
export type Change = { id: string; label: string; from: string; to: string }

/** Builds a change when the two values differ, otherwise returns null so callers can list fields unconditionally. */
export function diffField(
  id: string,
  label: string,
  from: unknown,
  to: unknown,
  format?: (value: unknown) => string,
): Change | null {
  if (JSON.stringify(from) === JSON.stringify(to)) {
    return null
  }
  const show = format ?? ((value: unknown) => String(value ?? ''))
  return { id, label, from: show(from), to: show(to) }
}

export function collectChanges(list: Array<Change | null>): Change[] {
  const result: Change[] = []
  for (const item of list) {
    if (item) {
      result.push(item)
    }
  }
  return result
}

const FLASH_MS = 1600

function jumpTo(id: string) {
  const row = document.getElementById(id)
  if (!row) {
    return
  }
  row.scrollIntoView({ block: 'center', behavior: 'smooth' })
  const own = row.matches('input, select, textarea, button')
  const target = own ? row : row.querySelector<HTMLElement>('input, select, textarea, button')
  target?.focus({ preventScroll: true })
  const flash = row.closest('.ui-setting') ?? row
  flash.classList.remove('is-flash')
  // Reading a layout property restarts the animation when the same row is picked twice.
  void flash.clientWidth
  flash.classList.add('is-flash')
  window.setTimeout(() => flash.classList.remove('is-flash'), FLASH_MS)
}

type UnsavedOptions = {
  changes: Change[]
  /** Resolves to false when saving failed, so the page stays where it is. */
  onSave: () => Promise<boolean | void>
  onDiscard: () => void
  saving?: boolean
  saveDisabled?: boolean
  /** Extra text after the count, for example who is affected. */
  meta?: ReactNode
  /** Text added to the count inside its button, for example the language being edited. */
  countSuffix?: string
  /** Extra summary next to the count, for example +3 −1. */
  diff?: ReactNode
  /** Turns the whole thing off, for read-only viewers. */
  disabled?: boolean
  saveLabel: string
  discardLabel: string
}

/** Tracks the unsaved changes of one form: the floating save bar, the leave dialog and the browser prompt. */
export function useUnsavedChanges(options: UnsavedOptions) {
  const { t } = useTranslation()
  const {
    changes,
    onSave,
    onDiscard,
    saving,
    saveDisabled,
    meta,
    diff,
    disabled,
    saveLabel,
    discardLabel,
    countSuffix,
  } = options
  const dirty = changes.length > 0 && !disabled
  const pendingLabel = t('unsaved.pendingWork')
  useEffect(() => {
    if (!dirty) {
      return undefined
    }
    return registerPendingWork(pendingLabel)
  }, [dirty, pendingLabel])
  const [busy, setBusy] = useState(false)
  const blocker = useBlocker({
    shouldBlockFn: () => dirty,
    withResolver: true,
    enableBeforeUnload: () => dirty,
  })

  const ids = new Set(changes.map((change) => change.id))
  const isDirty = (id: string) => ids.has(id)

  const saveAndLeave = async () => {
    setBusy(true)
    try {
      const result = await onSave()
      if (result === false) {
        blocker.reset?.()
      } else {
        blocker.proceed?.()
      }
    } finally {
      setBusy(false)
    }
  }

  const bar = (
    <>
      {dirty ? (
        <div className="ui-savebar ui-savebar--float" role="region" aria-label={t('unsaved.region')}>
          <span className="ui-savebar__dot" />
          <ChangeCount changes={changes} suffix={countSuffix} />
          {diff}
          {meta ? <span className="ui-savebar__meta">{meta}</span> : null}
          <div className="ui-toolbar ui-toolbar--tight ui-spacer">
            <Button variant="ghost" onClick={onDiscard}>
              {discardLabel}
            </Button>
            <Button variant="primary" loading={saving} disabled={saveDisabled} onClick={() => void onSave()}>
              {saveLabel}
            </Button>
          </div>
        </div>
      ) : null}
      <Dialog
        open={blocker.status === 'blocked'}
        onOpenChange={(open) => {
          if (!open) {
            blocker.reset?.()
          }
        }}
        title={t('unsaved.leaveTitle')}
        description={t('unsaved.leaveDesc', { count: changes.length })}
        icon={<IconAlert />}
        iconTone="warning"
        footer={
          <>
            <Button variant="ghost" onClick={() => blocker.proceed?.()}>
              {t('unsaved.discardAndLeave')}
            </Button>
            <span className="ui-spacer" />
            <Button variant="secondary" onClick={() => blocker.reset?.()}>
              {t('unsaved.stay')}
            </Button>
            <Button
              variant="primary"
              loading={busy}
              disabled={saveDisabled}
              onClick={() => void saveAndLeave()}
            >
              {t('unsaved.saveAndLeave')}
            </Button>
          </>
        }
      >
        <ul className="ui-dialog__changes">
          {changes.map((change) => (
            <li key={change.id + change.label}>
              {change.label}{' '}
              <span>
                · {change.from} → {change.to}
              </span>
            </li>
          ))}
        </ul>
      </Dialog>
    </>
  )

  return { dirty, isDirty, bar }
}

function ChangeCount({ changes, suffix }: { changes: Change[]; suffix?: string }) {
  const { t } = useTranslation()
  const [open, setOpen] = useState(false)
  const box = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (!open) {
      return undefined
    }
    const onPointer = (event: MouseEvent) => {
      if (box.current && !box.current.contains(event.target as Node)) {
        setOpen(false)
      }
    }
    const onKey = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        setOpen(false)
      }
    }
    document.addEventListener('mousedown', onPointer)
    document.addEventListener('keydown', onKey)
    return () => {
      document.removeEventListener('mousedown', onPointer)
      document.removeEventListener('keydown', onKey)
    }
  }, [open])

  return (
    <div className="ui-pop" ref={box}>
      <button
        type="button"
        className="ui-savebar__count"
        aria-haspopup="menu"
        aria-expanded={open}
        onClick={() => setOpen((value) => !value)}
      >
        {t('unsaved.count', { count: changes.length })}
        {suffix ? ` · ${suffix}` : null}
        <IconChevronUp />
      </button>
      {open ? (
        <div className="ui-menu ui-pop__menu ui-pop__menu--up" role="menu" aria-label={t('unsaved.list')}>
          <div className="ui-menu__label">{t('unsaved.jump')}</div>
          {changes.map((change) => (
            <button
              key={change.id + change.label}
              type="button"
              role="menuitem"
              className="ui-menu__item ui-change"
              onClick={() => {
                setOpen(false)
                jumpTo(change.id)
              }}
            >
              <span className="ui-change__field">{change.label}</span>
              <span className="ui-change__diff">
                {change.from} → {change.to}
              </span>
            </button>
          ))}
        </div>
      ) : null}
    </div>
  )
}
