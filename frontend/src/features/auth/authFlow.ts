/** Holds the 2FA challenge in memory between /login and /login/2fa; it must never be put in a URL. */
type Pending = { challengeToken: string; email: string }

let pending: Pending | null = null

export function setPendingChallenge(value: Pending | null): void {
  pending = value
}

export function getPendingChallenge(): Pending | null {
  return pending
}

/** Accepts only same-site relative paths so a crafted ?redirect= cannot send the user elsewhere. */
export function safeRedirect(target: string | undefined): string {
  if (!target || !target.startsWith('/') || target.startsWith('//') || target.startsWith('/\\')) {
    return '/'
  }
  return target
}
