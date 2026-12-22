import { useTranslation } from 'react-i18next'
import { Button, Field, Input } from '@/shared/ui/controls'
import { useToast } from '@/shared/ui/feedback'
import { IconCopy } from '@/shared/ui/icons'
import { copyText } from './common'

/** A read-only value with a button that copies it. */
export function CopyField({ label, value, copyLabel }: { label: string; value: string; copyLabel: string }) {
  const { t } = useTranslation('credentials')
  const toast = useToast()
  return (
    <Field label={label}>
      {({ id }) => (
        <span className="ui-input-wrap">
          <Input id={id} className="ui-mono has-action" readOnly value={value} />
          <Button
            variant="ghost"
            size="sm"
            icon
            className="ui-input-wrap__action"
            aria-label={copyLabel}
            onClick={() => void copyText(value, toast, t)}
          >
            <IconCopy />
          </Button>
        </span>
      )}
    </Field>
  )
}
