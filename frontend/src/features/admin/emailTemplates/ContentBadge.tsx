import { useTranslation } from 'react-i18next'
import { Badge } from '@/shared/ui/controls'

/** "Default" or "Edited · VI" / "Edited · VI and EN", from the languages that differ from the system wording. */
export function ContentBadge({ languages }: { languages: string[] }) {
  const { t } = useTranslation('admin')
  if (languages.length === 0) {
    return <Badge>{t('emailTemplates.default')}</Badge>
  }
  const label = languages.length > 1 ? t('emailTemplates.customizedBoth') : (languages[0] ?? '').toUpperCase()
  return <Badge tone="primary">{t('emailTemplates.customized', { languages: label })}</Badge>
}
