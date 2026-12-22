import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from 'react'
import { cn } from '../lib/cn'
import { IconAlert, IconCheckCircle, IconInfo, IconSearch, IconX, IconXCircle } from './icons'
import { Button } from './controls'

export type Tone = 'info' | 'success' | 'warning' | 'danger'
const toneIcon = {
  info: IconInfo,
  success: IconCheckCircle,
  warning: IconAlert,
  danger: IconXCircle,
} as const

export function Alert({
  tone = 'info',
  title,
  children,
  actions,
  role,
  icon,
}: {
  tone?: Tone
  title?: ReactNode
  children?: ReactNode
  actions?: ReactNode
  role?: 'alert' | 'status' | 'note'
  icon?: ReactNode
}) {
  const Icon = toneIcon[tone]
  return (
    <div
      className={cn('ui-alert', `ui-alert--${tone}`)}
      role={role ?? (tone === 'danger' ? 'alert' : 'status')}
    >
      {icon ?? <Icon />}
      <div>
        {title ? <div className="ui-alert__title">{title}</div> : null}
        {children ? <div className="ui-alert__text">{children}</div> : null}
      </div>
      {actions ? <div className="ui-alert__actions">{actions}</div> : null}
    </div>
  )
}

type ToastItem = {
  id: number
  tone: 'success' | 'warning' | 'danger' | 'info'
  title: ReactNode
  text?: ReactNode
  actionLabel?: string
  onAction?: () => void
}
type ToastApi = { show: (t: Omit<ToastItem, 'id'>) => void }
const ToastContext = createContext<ToastApi | null>(null)

const TOAST_MS = 5000
const MAX_TOASTS = 3
const TOAST_EXIT_MS = 140

/** A success hides itself after 5 s (the countdown pauses while the pointer or focus is on it); an error stays until it is closed. */
function ToastView({
  item: t,
  closeLabel,
  onDismiss,
}: {
  item: ToastItem
  closeLabel: string
  onDismiss: (id: number) => void
}) {
  const [leaving, setLeaving] = useState(false)
  const [paused, setPaused] = useState(false)
  const Icon = toneIcon[t.tone]

  useEffect(() => {
    if (paused || leaving || t.tone === 'danger') {
      return
    }
    const timer = window.setTimeout(() => setLeaving(true), TOAST_MS)
    return () => window.clearTimeout(timer)
  }, [paused, leaving, t.tone])

  useEffect(() => {
    if (!leaving) {
      return
    }
    const timer = window.setTimeout(() => onDismiss(t.id), TOAST_EXIT_MS)
    return () => window.clearTimeout(timer)
  }, [leaving, onDismiss, t.id])

  return (
    <div
      role={t.tone === 'danger' ? 'alert' : 'status'}
      className={cn(
        'ui-toast',
        t.tone !== 'info' && `ui-toast--${t.tone}`,
        !t.text && !t.actionLabel && 'ui-toast--single',
        leaving && 'is-leaving',
      )}
      onMouseEnter={() => setPaused(true)}
      onMouseLeave={() => setPaused(false)}
      onFocus={() => setPaused(true)}
      onBlur={() => setPaused(false)}
    >
      <Icon />
      <div className="ui-toast__body">
        <span className="ui-toast__title">{t.title}</span>
        {t.text ? <span className="ui-toast__text">{t.text}</span> : null}
        {t.actionLabel ? (
          <button
            type="button"
            className="ui-toast__action"
            onClick={() => {
              t.onAction?.()
              setLeaving(true)
            }}
          >
            {t.actionLabel}
          </button>
        ) : null}
      </div>
      <Button
        variant="ghost"
        size="sm"
        icon
        className="ui-toast__close"
        aria-label={closeLabel}
        onClick={() => setLeaving(true)}
      >
        <IconX />
      </Button>
    </div>
  )
}

export function ToastProvider({
  children,
  closeLabel = 'Close',
}: {
  children: ReactNode
  closeLabel?: string
}) {
  const [items, setItems] = useState<ToastItem[]>([])
  const nextId = useRef(1)
  const dismiss = useCallback((id: number) => setItems((cur) => cur.filter((t) => t.id !== id)), [])
  const show = useCallback((t: Omit<ToastItem, 'id'>) => {
    const id = nextId.current++
    setItems((cur) => [...cur, { ...t, id }].slice(-MAX_TOASTS))
  }, [])
  const api = useMemo(() => ({ show }), [show])
  return (
    <ToastContext.Provider value={api}>
      {children}
      <div className="ui-toast-region" role="region" aria-live="polite" aria-label="Notifications">
        {items.map((t) => (
          <ToastView key={t.id} item={t} closeLabel={closeLabel} onDismiss={dismiss} />
        ))}
      </div>
    </ToastContext.Provider>
  )
}

export function useToast(): ToastApi {
  const ctx = useContext(ToastContext)
  if (!ctx) throw new Error('useToast phải nằm trong ToastProvider')
  return ctx
}

export function EmptyState({
  icon,
  title,
  text,
  actions,
  tone,
}: {
  icon?: ReactNode
  title: ReactNode
  text?: ReactNode
  actions?: ReactNode
  tone?: 'danger' | 'warning' | 'success'
}) {
  return (
    <div className="ui-empty">
      <span className={cn('ui-empty__icon', tone && `ui-empty__icon--${tone}`)}>
        {icon ?? <IconSearch />}
      </span>
      <h3 className="ui-empty__title">{title}</h3>
      {text ? <p className="ui-empty__text">{text}</p> : null}
      {actions ? <div className="ui-empty__actions">{actions}</div> : null}
    </div>
  )
}

function pageList(page: number, total: number): Array<number | 'gap'> {
  if (total <= 7) return Array.from({ length: total }, (_, i) => i + 1)
  const out: Array<number | 'gap'> = [1]
  const start = Math.max(2, page - 1)
  const end = Math.min(total - 1, page + 1)
  if (start > 2) out.push('gap')
  for (let p = start; p <= end; p++) out.push(p)
  if (end < total - 1) out.push('gap')
  out.push(total)
  return out
}

export function Pager({
  page,
  totalPages,
  onPage,
  labels,
}: {
  page: number
  totalPages: number
  onPage: (p: number) => void
  labels: { nav: string; prev: string; next: string }
}) {
  return (
    <nav className="ui-pager" aria-label={labels.nav}>
      <Button
        variant="secondary"
        size="sm"
        icon
        aria-label={labels.prev}
        disabled={page <= 1}
        onClick={() => onPage(page - 1)}
      >
        <svg
          viewBox="0 0 24 24"
          fill="none"
          stroke="currentColor"
          strokeWidth="1.8"
          strokeLinecap="round"
          strokeLinejoin="round"
          aria-hidden="true"
        >
          <path d="m15 18-6-6 6-6" />
        </svg>
      </Button>
      {pageList(page, totalPages).map((p, i) =>
        p === 'gap' ? (
          <span key={`g${i}`} className="ui-pager__gap">
            …
          </span>
        ) : (
          <button
            key={p}
            type="button"
            className="ui-pager__page"
            aria-current={p === page ? 'page' : undefined}
            onClick={() => onPage(p)}
          >
            {p}
          </button>
        ),
      )}
      <Button
        variant="secondary"
        size="sm"
        icon
        aria-label={labels.next}
        disabled={page >= totalPages}
        onClick={() => onPage(page + 1)}
      >
        <svg
          viewBox="0 0 24 24"
          fill="none"
          stroke="currentColor"
          strokeWidth="1.8"
          strokeLinecap="round"
          strokeLinejoin="round"
          aria-hidden="true"
        >
          <path d="m9 18 6-6-6-6" />
        </svg>
      </Button>
    </nav>
  )
}

export function PagerBar({ summary, children }: { summary: ReactNode; children?: ReactNode }) {
  return (
    <div className="ui-pager-bar">
      <span>{summary}</span>
      {children ? <div className="ui-spacer">{children}</div> : null}
    </div>
  )
}

export function useEscape(onEscape: () => void, active = true) {
  useEffect(() => {
    if (!active) return
    const h = (e: KeyboardEvent) => {
      if (e.key === 'Escape') onEscape()
    }
    document.addEventListener('keydown', h)
    return () => document.removeEventListener('keydown', h)
  }, [onEscape, active])
}
