import { readFileSync } from 'node:fs'
import { expect, type APIRequestContext, type Page } from '@playwright/test'

export const ADMIN_EMAIL = process.env.E2E_ADMIN_EMAIL ?? 'admin@congty.vn'
/** Secrets come from the environment only; tests that need them skip when they are missing. */
export const ADMIN_PASSWORD = process.env.E2E_ADMIN_PASSWORD ?? ''
export const API_LOG = process.env.E2E_API_LOG ?? ''
export const STRONG_PASSWORD = 'Sapa-Mua-2026-x'

export async function signIn(page: Page, email: string, password: string, from = '/login'): Promise<void> {
  await page.goto(from)
  await page.getByLabel('Email công ty').fill(email)
  await page.locator('#login-password').fill(password)
  await page.getByRole('button', { name: 'Đăng nhập' }).click()
}

export async function apiLogin(request: APIRequestContext, email: string, password: string): Promise<string> {
  const response = await request.post('/auth/login', { data: { email, password } })
  const body = await response.json()
  expect(body.success, JSON.stringify(body)).toBe(true)
  return body.data.accessToken as string
}

export function authHeader(token: string): Record<string, string> {
  return { Authorization: `Bearer ${token}` }
}

/** Reads the newest link the stub email sender logged for an address (needs Email:LogLinks=true). */
export function findEmailLink(email: string, kind: 'accept-invite' | 'reset-password'): string | null {
  const lines = readFileSync(API_LOG, 'utf8').split('\n').reverse()
  for (const line of lines) {
    if (!line.includes('EMAIL-STUB') || !line.includes(email)) continue
    try {
      const entry = JSON.parse(line) as Record<string, string>
      const text = `${entry.Body ?? ''} ${entry['@mt'] ?? ''}`
      const match = new RegExp(`https?://[^\\s"]*/${kind}\\?[^\\s"]+`).exec(text)
      if (match) return match[0]
    } catch {
      /* not a JSON line */
    }
  }
  return null
}
