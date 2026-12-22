import { createHmac } from 'node:crypto'
import { expect, test, type APIRequestContext, type Page } from '@playwright/test'
import {
  ADMIN_EMAIL,
  ADMIN_PASSWORD,
  API_LOG,
  STRONG_PASSWORD,
  apiLogin,
  authHeader,
  findEmailLink,
  signIn,
} from './helpers'

/** RFC 6238 TOTP (SHA-1, 30 s, 6 digits), the algorithm the backend's authenticator provider verifies. */
function totp(base32: string): string {
  const alphabet = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ234567'
  let bits = 0
  let value = 0
  const bytes: number[] = []
  for (const char of base32.replace(/\s/g, '').toUpperCase()) {
    value = (value << 5) | alphabet.indexOf(char)
    bits += 5
    if (bits >= 8) {
      bytes.push((value >>> (bits - 8)) & 0xff)
      bits -= 8
    }
  }
  const counter = Buffer.alloc(8)
  counter.writeBigUInt64BE(BigInt(Math.floor(Date.now() / 1000 / 30)))
  const hash = createHmac('sha1', Buffer.from(bytes)).update(counter).digest()
  const offset = hash[hash.length - 1] & 0x0f
  const binary =
    ((hash[offset] & 0x7f) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3]
  return String(binary % 1_000_000).padStart(6, '0')
}

async function typeOtp(page: Page, code: string): Promise<void> {
  await page.locator('.ui-otp input').first().click()
  await page.keyboard.type(code)
}

async function signOut(page: Page): Promise<void> {
  await page.context().clearCookies()
  await page.evaluate(() => {
    localStorage.removeItem('portal.token')
    sessionStorage.clear()
  })
  await page.goto('/login')
}

/** Creates an active staff user (no admin rights) through the invitation flow and returns its email. */
async function createActiveUser(page: Page, request: APIRequestContext): Promise<string> {
  const stamp = Date.now()
  const email = `e2e.2fa.${stamp}@congty.vn`
  const adminToken = await apiLogin(request, ADMIN_EMAIL, ADMIN_PASSWORD)
  const roles = (await (await request.get('/api/roles', { headers: authHeader(adminToken) })).json())
    .data as Array<{ id: string; name: string }>
  const staff = roles.find((r) => r.name === 'Nhân viên') ?? roles[0]
  const invited = await request.post('/api/users/invite', {
    headers: authHeader(adminToken),
    data: { email, fullName: `Two Factor ${stamp}`, roleIds: [staff.id] },
  })
  expect((await invited.json()).success).toBe(true)
  await expect.poll(() => findEmailLink(email, 'accept-invite'), { timeout: 15_000 }).not.toBeNull()
  await page.goto(`/accept-invite${new URL(findEmailLink(email, 'accept-invite') ?? '').search}`)
  await page.locator('#new-password').fill(STRONG_PASSWORD)
  await page.locator('#confirm-password').fill(STRONG_PASSWORD)
  await page.getByRole('button', { name: 'Tạo mật khẩu & đăng nhập' }).click()
  await expect(page).not.toHaveURL(/accept-invite/)
  await signOut(page)
  await expect(page).toHaveURL(/\/login/)
  return email
}

test.describe('two-factor sign-in', () => {
  test.skip(
    !ADMIN_PASSWORD || !API_LOG,
    'needs E2E_ADMIN_PASSWORD and E2E_API_LOG (API started with Email__LogLinks=true)',
  )

  test('enable 2FA in settings, then sign in with an authenticator code, a wrong code and a recovery code', async ({
    page,
    request,
  }) => {
    const email = await createActiveUser(page, request)
    await signIn(page, email, STRONG_PASSWORD)
    await expect(page).not.toHaveURL(/\/login/)
    await page.goto('/settings/security')
    await page.getByRole('button', { name: 'Bật xác thực 2 lớp' }).click()

    // Step 1: the setup key is shown next to the QR code. Step 2: the code input submits itself once 6 digits are typed.
    await expect(page.getByRole('dialog').getByText('Bước 1 trên 3')).toBeVisible()
    await expect(page.getByLabel('Không quét được? Nhập khoá này')).toHaveValue(/[A-Z2-7 ]{20,}/)
    const secret = (await page.getByLabel('Không quét được? Nhập khoá này').inputValue()).replace(/\s+/g, '')
    await page.getByRole('button', { name: 'Tiếp tục' }).click()
    await expect(page.getByRole('dialog').getByText('Bước 2 trên 3')).toBeVisible()
    await typeOtp(page, totp(secret))
    await expect(page.getByText('Đã bật xác thực 2 lớp').first()).toBeVisible()
    const recovery = (await page.getByRole('dialog').locator('.ui-codes li').allInnerTexts())
      .map((c) => c.trim())
      .filter(Boolean)
    expect(recovery.length).toBe(10)
    // "Done" stays disabled until the user confirms they saved the codes.
    await expect(page.getByRole('button', { name: 'Xong' })).toBeDisabled()
    await page.getByLabel('Tôi đã lưu các mã này ở nơi an toàn').check()
    await page.getByRole('button', { name: 'Xong' }).click()

    // Sign out and back in: the password step now asks for a second factor.
    await signOut(page)
    await signIn(page, email, STRONG_PASSWORD)
    await expect(page).toHaveURL(/\/login\/2fa/)

    // A wrong code is rejected and keeps the user on the challenge screen.
    await typeOtp(page, '000000')
    await expect(page.getByRole('alert').first()).toBeVisible()
    await expect(page).toHaveURL(/\/login\/2fa/)

    // The right authenticator code signs in.
    await typeOtp(page, totp(secret))
    await expect(page).not.toHaveURL(/\/login/)

    // A recovery code works once.
    await signOut(page)
    await signIn(page, email, STRONG_PASSWORD)
    await expect(page).toHaveURL(/\/login\/2fa/)
    await page.getByRole('button', { name: 'Dùng mã khôi phục' }).click()
    await page.locator('#recovery-code').fill(recovery[0])
    await page.getByRole('button', { name: 'Xác nhận' }).click()
    await expect(page).not.toHaveURL(/\/login/)
  })
})
