import { createContext, useContext } from 'react'
import { useTranslation } from 'react-i18next'

/** The staff portal puts a heading above each settings page; the admin account pages rely on the page title instead. */
export const SectionHeadContext = createContext(false)

export type SectionKey = 'profile' | 'appearance' | 'security' | 'notifications'

export function SectionHead({ section }: { section: SectionKey }) {
  const { t } = useTranslation('admin')
  const visible = useContext(SectionHeadContext)
  if (!visible) {
    return null
  }
  return (
    <div>
      <h2 className="ui-heading">{t(`account.heads.${section}.title`)}</h2>
      <p className="ui-page-desc">{t(`account.heads.${section}.desc`)}</p>
    </div>
  )
}
