import type { CredentialFieldSpec } from '@/shared/api/generated/models'
import { emptyValue, type ValueState } from '../fields'
import { ValueField } from '../ValueField'
import type { FileLimits, ValueError } from '../valueRules'

export type PublicValues = Record<string, ValueState>

/** The inputs of a request link, in the order the creator set them. */
export function PublicFields({
  specs,
  values,
  errors,
  onChange,
  onError,
  limits,
}: {
  specs: CredentialFieldSpec[]
  values: PublicValues
  errors: Record<string, ValueError>
  onChange: (key: string, value: ValueState) => void
  onError: (key: string, error: ValueError | undefined) => void
  limits: FileLimits
}) {
  return (
    <>
      {specs.map((spec) => {
        const key = spec.key ?? ''
        return (
          <ValueField
            key={key}
            spec={spec}
            value={values[key] ?? emptyValue}
            error={errors[key]}
            onChange={(value) => onChange(key, value)}
            onError={(error) => onError(key, error)}
            limits={limits}
          />
        )
      })}
    </>
  )
}
