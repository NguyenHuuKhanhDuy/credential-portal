export type PasswordRuleKey = 'length' | 'mixed' | 'personal'

export type PasswordCheck = {
  rules: Record<PasswordRuleKey, boolean>
  /** 0 when empty, otherwise 1 to 4. Only a hint: the real rules are the three above plus server checks. */
  level: 0 | 1 | 2 | 3 | 4
}

export const MIN_PASSWORD_LENGTH = 12

export function containsPersonalData(password: string, email: string, fullName: string): boolean {
  const lower = password.toLowerCase()
  const local = email.split('@')[0]?.toLowerCase() ?? ''
  if (local.length >= 3 && lower.includes(local)) {
    return true
  }
  return fullName
    .toLowerCase()
    .split(/\s+/)
    .some((part) => part.length >= 3 && lower.includes(part))
}

export function checkPassword(password: string, email: string, fullName: string): PasswordCheck {
  const length = password.length >= MIN_PASSWORD_LENGTH
  const mixed = /[A-Z]/.test(password) && /[a-z]/.test(password) && /[0-9]/.test(password)
  const personal = password.length > 0 && !containsPersonalData(password, email, fullName)
  if (password.length === 0) {
    return { rules: { length, mixed, personal }, level: 0 }
  }
  const score = 1 + Number(length) + Number(mixed && personal) + Number(password.length >= 16 && mixed)
  const level = Math.min(4, score) as 1 | 2 | 3 | 4
  return { rules: { length, mixed, personal }, level }
}
