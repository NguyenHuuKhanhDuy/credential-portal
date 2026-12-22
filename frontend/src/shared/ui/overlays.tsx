import { IconCheck, IconChevronDown } from './icons'
import { Dialog as RDialog, DropdownMenu as RMenu, Popover as RPopover, Tooltip as RTooltip } from 'radix-ui'
import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { cn } from '../lib/cn'
import { useScrollHints } from '../lib/useScrollHints'
import { Button } from './controls'

export function Dialog({
  open,
  onOpenChange,
  title,
  description,
  icon,
  iconTone,
  size,
  footer,
  children,
  trigger,
  role,
}: {
  open?: boolean
  onOpenChange?: (open: boolean) => void
  title: ReactNode
  description?: ReactNode
  icon?: ReactNode
  iconTone?: 'danger' | 'warning' | 'primary'
  role?: 'alertdialog'
  size?: 'md'
  footer?: ReactNode
  children?: ReactNode
  trigger?: ReactNode
}) {
  const { t } = useTranslation()
  const [attachBody, hints, scrollToAlert] = useScrollHints()
  return (
    <RDialog.Root open={open} onOpenChange={onOpenChange}>
      {trigger ? <RDialog.Trigger asChild>{trigger}</RDialog.Trigger> : null}
      <RDialog.Portal>
        <RDialog.Overlay className="ui-overlay">
          <RDialog.Content
            className={cn('ui-dialog', size === 'md' && 'ui-dialog--md')}
            {...(role ? { role } : {})}
            onOpenAutoFocus={(event) => {
              // Landing on the first radio card would draw its focus halo as soon as the dialog opens.
              const content = event.target as HTMLElement
              const first = content.querySelector<HTMLElement>(
                'input, select, textarea, button, [tabindex]:not([tabindex="-1"])',
              )
              if (first?.getAttribute('role') === 'radio') {
                event.preventDefault()
                content.focus()
              }
            }}
            onInteractOutside={(event) => {
              if ((event.target as HTMLElement | null)?.closest('.ui-toast-region')) {
                event.preventDefault()
              }
            }}
          >
            <div className="ui-dialog__header">
              {icon ? (
                <span className={cn('ui-dialog__icon', iconTone && `ui-dialog__icon--${iconTone}`)}>
                  {icon}
                </span>
              ) : null}
              <div>
                <RDialog.Title className="ui-dialog__title">{title}</RDialog.Title>
                {description ? (
                  <RDialog.Description className="ui-dialog__desc">{description}</RDialog.Description>
                ) : null}
              </div>
            </div>
            {children ? (
              <div
                ref={attachBody}
                className={cn(
                  'ui-dialog__body',
                  hints.scrolled && 'is-scrolled',
                  hints.hasMore && 'has-more',
                )}
              >
                {children}
              </div>
            ) : null}
            {footer ? (
              <div className="ui-dialog__footer">
                {hints.hiddenAlerts > 0 ? (
                  <button
                    type="button"
                    className="ui-dialog__more ui-dialog__more--warning ui-btn ui-btn--ghost ui-btn--sm"
                    onClick={scrollToAlert}
                  >
                    <IconChevronDown />
                    {t('dialog.alertsBelow', { count: hints.hiddenAlerts })}
                  </button>
                ) : (
                  <span className="ui-dialog__more">
                    <IconChevronDown />
                    {t('dialog.moreBelow')}
                  </span>
                )}
                {footer}
              </div>
            ) : null}
          </RDialog.Content>
        </RDialog.Overlay>
      </RDialog.Portal>
    </RDialog.Root>
  )
}

export const DialogClose = RDialog.Close

export function ConfirmDialog({
  open,
  onOpenChange,
  title,
  description,
  icon,
  iconTone,
  confirmLabel,
  cancelLabel,
  danger,
  loading,
  onConfirm,
  children,
}: {
  open: boolean
  onOpenChange: (open: boolean) => void
  title: ReactNode
  description?: ReactNode
  icon?: ReactNode
  iconTone?: 'danger' | 'warning' | 'primary'
  confirmLabel: string
  cancelLabel: string
  danger?: boolean
  loading?: boolean
  onConfirm: () => void
  children?: ReactNode
}) {
  return (
    <Dialog
      open={open}
      onOpenChange={onOpenChange}
      title={title}
      description={description}
      icon={icon}
      iconTone={iconTone}
      footer={
        <>
          <Button variant="secondary" onClick={() => onOpenChange(false)}>
            {cancelLabel}
          </Button>
          <Button variant={danger ? 'danger' : 'primary'} loading={loading} onClick={onConfirm}>
            {confirmLabel}
          </Button>
        </>
      }
    >
      {children}
    </Dialog>
  )
}

export function Menu({
  trigger,
  children,
  align = 'end',
  side = 'bottom',
  label,
  wide,
}: {
  trigger: ReactNode
  children: ReactNode
  align?: 'start' | 'end'
  side?: 'top' | 'bottom'
  label?: string
  wide?: boolean
}) {
  return (
    <RMenu.Root>
      <RMenu.Trigger asChild>{trigger}</RMenu.Trigger>
      <RMenu.Portal>
        <RMenu.Content
          className={cn('ui-menu', wide && 'ui-menu--wide')}
          align={align}
          side={side}
          sideOffset={6}
          collisionPadding={12}
          aria-label={label}
        >
          {children}
        </RMenu.Content>
      </RMenu.Portal>
    </RMenu.Root>
  )
}

export function MenuLabel({ children }: { children: ReactNode }) {
  return <RMenu.Label className="ui-menu__label">{children}</RMenu.Label>
}

export function MenuItem({
  icon,
  danger,
  hint,
  disabled,
  blocked,
  onSelect,
  children,
}: {
  icon?: ReactNode
  danger?: boolean
  hint?: ReactNode
  disabled?: boolean
  /** Out of the caller's reach: it keeps its focus, and the note of the menu says why. */
  blocked?: boolean
  onSelect?: () => void
  children: ReactNode
}) {
  return (
    <RMenu.Item
      className={cn('ui-menu__item', danger && 'ui-menu__item--danger')}
      disabled={disabled}
      aria-disabled={blocked || undefined}
      onSelect={(event) => {
        if (blocked) {
          event.preventDefault()
          return
        }
        onSelect?.()
      }}
    >
      {icon}
      {children}
      {hint ? <span className="ui-menu__hint">{hint}</span> : null}
    </RMenu.Item>
  )
}

export function MenuNote({ children }: { children: ReactNode }) {
  return <div className="ui-menu__note">{children}</div>
}

export function MenuSeparator() {
  return <RMenu.Separator className="ui-menu__sep" />
}

export function TooltipProvider({ children }: { children: ReactNode }) {
  return <RTooltip.Provider delayDuration={200}>{children}</RTooltip.Provider>
}

export function Tooltip({
  label,
  hint,
  side = 'top',
  children,
}: {
  label: ReactNode
  hint?: ReactNode
  side?: 'top' | 'right' | 'bottom' | 'left'
  children: ReactNode
}) {
  return (
    <RTooltip.Root>
      <RTooltip.Trigger asChild>{children}</RTooltip.Trigger>
      <RTooltip.Portal>
        <RTooltip.Content className="ui-tooltip" side={side} sideOffset={8}>
          {label}
          {hint ? <kbd>{hint}</kbd> : null}
        </RTooltip.Content>
      </RTooltip.Portal>
    </RTooltip.Root>
  )
}

export function Popover({
  trigger,
  children,
  align = 'start',
  open,
  onOpenChange,
  className = 'ui-menu',
}: {
  trigger: ReactNode
  children: ReactNode
  align?: 'start' | 'end' | 'center'
  open?: boolean
  onOpenChange?: (open: boolean) => void
  className?: string
}) {
  return (
    <RPopover.Root open={open} onOpenChange={onOpenChange}>
      <RPopover.Trigger asChild>{trigger}</RPopover.Trigger>
      <RPopover.Portal>
        <RPopover.Content className={className} align={align} sideOffset={6}>
          {children}
        </RPopover.Content>
      </RPopover.Portal>
    </RPopover.Root>
  )
}

export function MenuRadioGroup({
  value,
  onValueChange,
  children,
}: {
  value: string
  onValueChange: (value: string) => void
  children: ReactNode
}) {
  return (
    <RMenu.RadioGroup value={value} onValueChange={onValueChange}>
      {children}
    </RMenu.RadioGroup>
  )
}

export function MenuRadioItem({
  value,
  lang,
  hint,
  icon,
  children,
}: {
  value: string
  lang?: string
  hint?: ReactNode
  icon?: ReactNode
  children: ReactNode
}) {
  return (
    <RMenu.RadioItem className="ui-menu__item" value={value} lang={lang}>
      {icon}
      <span className="ui-lang__name">{children}</span>
      {hint ? <span className="ui-menu__hint">{hint}</span> : null}
      <span className="ui-lang__tick">
        <RMenu.ItemIndicator>
          <IconCheck />
        </RMenu.ItemIndicator>
      </span>
    </RMenu.RadioItem>
  )
}
