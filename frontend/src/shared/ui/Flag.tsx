import type { Language } from '@/shared/i18n'
import { cn } from '@/shared/lib/cn'

// A new language needs one entry here and one rule in ui-kit.css (the flag colours live only in the kit).
const FLAG_CLASS: Record<Language, string> = { vi: 'ui-flag--vn', en: 'ui-flag--us' }

/** Decorative flag; it always sits next to the language name or code, so it is hidden from assistive technology. */
export function Flag({ language, large }: { language: string; large?: boolean }) {
  const modifier = FLAG_CLASS[language as Language]
  return <span className={cn('ui-flag', modifier, large && 'ui-flag--lg')} aria-hidden="true" />
}
