import { expect, test } from '@playwright/test'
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

test.describe('invitation and permissions flow', () => {
  test.skip(
    !ADMIN_PASSWORD || !API_LOG,
    'needs E2E_ADMIN_PASSWORD and E2E_API_LOG (API started with Email__LogLinks=true)',
  )

  test('invite -> accept -> permission removal takes effect immediately', async ({ page, request }) => {
    const stamp = Date.now()
    const email = `e2e.${stamp}@congty.vn`
    const adminToken = await apiLogin(request, ADMIN_EMAIL, ADMIN_PASSWORD)

    // Admin prepares a role that can view and lock users.
    const created = await request.post('/api/roles', {
      headers: authHeader(adminToken),
      data: { name: `E2E ${stamp}`, description: 'e2e', permissions: [] },
    })
    const roleId = (await created.json()).data.id as string
    const withLock = [
      { code: 'users.view', scope: 'Company' },
      { code: 'users.lock', scope: null },
    ]
    const update = (permissions: unknown[]) =>
      request.put(`/api/roles/${roleId}`, {
        headers: authHeader(adminToken),
        data: { name: `E2E ${stamp}`, description: 'e2e', permissions },
      })
    expect((await update(withLock)).ok()).toBe(true)

    const invited = await request.post('/api/users/invite', {
      headers: authHeader(adminToken),
      data: { email, fullName: `E2E User ${stamp}`, roleIds: [roleId] },
    })
    expect((await invited.json()).success).toBe(true)

    // The invited user opens the emailed link and sets a password.
    await expect.poll(() => findEmailLink(email, 'accept-invite'), { timeout: 15_000 }).not.toBeNull()
    const link = new URL(findEmailLink(email, 'accept-invite') ?? '')
    await page.goto(`/accept-invite${link.search}`)
    await page.locator('#new-password').fill(STRONG_PASSWORD)
    await page.locator('#confirm-password').fill(STRONG_PASSWORD)
    await page.getByRole('button', { name: 'Tạo mật khẩu & đăng nhập' }).click()

    // Accepting the invitation signs the person in: can see users and has the lock action.
    await expect(page).toHaveURL(/\/admin\/dashboard/)
    await page.goto('/admin/users')
    await expect(
      page.getByRole('navigation', { name: 'Main' }).getByRole('link', { name: 'Vai trò & quyền' }),
    ).toHaveCount(0)
    await page
      .getByRole('button', { name: new RegExp(`Thao tác cho (?!E2E User ${stamp})`) })
      .first()
      .click()
    await expect(page.getByRole('menuitem', { name: /Khoá tài khoản|Mở khoá tài khoản/ })).toBeVisible()
    await page.keyboard.press('Escape')

    // Admin removes users.lock: the very next call by that user is refused.
    expect((await update([withLock[0]])).ok()).toBe(true)
    const userToken = await apiLogin(request, email, STRONG_PASSWORD)
    const denied = await request.post('/api/users/lock', {
      headers: authHeader(userToken),
      data: { userIds: [], locked: true },
    })
    expect(denied.status()).toBe(403)

    // A fresh page load no longer offers the action, and an unauthorised URL shows the 403 screen.
    await page.reload()
    await page
      .getByRole('button', { name: new RegExp(`Thao tác cho (?!E2E User ${stamp})`) })
      .first()
      .click()
    await expect(page.getByRole('menuitem', { name: /Khoá tài khoản|Mở khoá tài khoản/ })).toHaveCount(0)
    await page.keyboard.press('Escape')
    await page.goto('/admin/audit')
    await expect(page.getByRole('heading', { name: 'Bạn chưa có quyền xem trang này' })).toBeVisible()
  })

  test('forgot password sends a working reset link', async ({ page, request }) => {
    const adminToken = await apiLogin(request, ADMIN_EMAIL, ADMIN_PASSWORD)
    const roles = (await (await request.get('/api/roles', { headers: authHeader(adminToken) })).json())
      .data as Array<{ id: string; isSystem: boolean }>
    const stamp = Date.now()
    const email = `e2e.reset.${stamp}@congty.vn`
    const invited = await request.post('/api/users/invite', {
      headers: authHeader(adminToken),
      data: { email, fullName: `Reset ${stamp}`, roleIds: [roles[0].id] },
    })
    expect((await invited.json()).success).toBe(true)
    await expect.poll(() => findEmailLink(email, 'accept-invite'), { timeout: 15_000 }).not.toBeNull()
    await page.goto(`/accept-invite${new URL(findEmailLink(email, 'accept-invite') ?? '').search}`)
    await page.locator('#new-password').fill(STRONG_PASSWORD)
    await page.locator('#confirm-password').fill(STRONG_PASSWORD)
    await page.getByRole('button', { name: 'Kích hoạt tài khoản' }).click()
    await expect(page).toHaveURL(/\/login/)

    await page.goto('/forgot-password')
    await page.getByLabel('Email công ty').fill(email)
    await page.getByRole('button', { name: 'Gửi liên kết đặt lại' }).click()
    await expect(page.getByRole('heading', { name: 'Kiểm tra email của bạn' })).toBeVisible()
    await expect.poll(() => findEmailLink(email, 'reset-password'), { timeout: 15_000 }).not.toBeNull()

    const newPassword = 'E2e-Reset-98765'
    await page.goto(`/reset-password${new URL(findEmailLink(email, 'reset-password') ?? '').search}`)
    await page.locator('#new-password').fill(newPassword)
    await page.locator('#confirm-password').fill(newPassword)
    await page.getByRole('button', { name: 'Đặt mật khẩu' }).click()
    await expect(page).toHaveURL(/\/login/)
    await signIn(page, email, newPassword)
    await expect(page).not.toHaveURL(/\/login/)
  })
})
