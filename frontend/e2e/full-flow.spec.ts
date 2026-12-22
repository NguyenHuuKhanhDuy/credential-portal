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

test.describe('full flow through the UI', () => {
  test.skip(
    !ADMIN_PASSWORD || !API_LOG,
    'needs E2E_ADMIN_PASSWORD and E2E_API_LOG (API started with Email__LogLinks=true)',
  )

  test('admin invites -> invitee accepts -> admin assigns a role -> invitee gets access -> signs out -> session expires', async ({
    browser,
    request,
  }) => {
    const stamp = Date.now()
    const email = `e2e.flow.${stamp}@congty.vn`
    const roleName = `E2E Flow ${stamp}`

    // A role that can view users exists before the invitation (created through the API to keep the test focused).
    const adminToken = await apiLogin(request, ADMIN_EMAIL, ADMIN_PASSWORD)
    const created = await request.post('/api/roles', {
      headers: authHeader(adminToken),
      data: { name: roleName, description: 'e2e', permissions: [{ code: 'users.view', scope: 'Company' }] },
    })
    expect((await created.json()).success).toBe(true)

    const adminContext = await browser.newContext()
    const admin = await adminContext.newPage()
    const userContext = await browser.newContext()
    const user = await userContext.newPage()

    // 1. The administrator signs in and invites a person from the users screen.
    await signIn(admin, ADMIN_EMAIL, ADMIN_PASSWORD)
    await expect(admin).toHaveURL(/\/admin\/dashboard/)
    await admin.goto('/admin/users')
    await admin.getByRole('button', { name: 'Mời người dùng' }).click()
    const invite = admin.getByRole('dialog')
    await invite.getByRole('textbox', { name: 'Email' }).fill(email)
    await invite.getByRole('button', { name: 'Gửi 1 lời mời' }).click()
    await expect(admin.getByText('Đã gửi 1 lời mời')).toBeVisible()

    // 2. The invitee opens the emailed link and sets a password.
    await expect.poll(() => findEmailLink(email, 'accept-invite'), { timeout: 15_000 }).not.toBeNull()
    await user.goto(`/accept-invite${new URL(findEmailLink(email, 'accept-invite') ?? '').search}`)
    await user.locator('#new-password').fill(STRONG_PASSWORD)
    await user.locator('#confirm-password').fill(STRONG_PASSWORD)
    await user.getByRole('button', { name: 'Tạo mật khẩu & đăng nhập' }).click()

    // 3. Accepting signs the person in; as a plain employee they have no admin site.
    await expect(user).not.toHaveURL(/\/login|\/accept-invite/)
    await user.goto('/admin/users')
    await expect(user.getByRole('heading', { name: 'Bạn chưa có quyền xem trang này' })).toBeVisible()

    // 4. The administrator changes the role of that person from the row menu.
    await admin.getByRole('textbox', { name: 'Tìm theo tên hoặc email' }).fill(email)
    await expect(admin.getByRole('button', { name: `Thao tác cho E2e Flow ${stamp}` })).toBeVisible()
    await admin.getByRole('button', { name: `Thao tác cho E2e Flow ${stamp}` }).click()
    await admin.getByRole('menuitem', { name: 'Đổi vai trò' }).click()
    const roles = admin.getByRole('dialog')
    await roles.getByText(roleName).click()
    await roles.getByRole('button', { name: 'Lưu' }).click()
    await expect(admin.getByText('Đã đổi vai trò cho 1 người dùng')).toBeVisible()

    // 5. The new permission applies on the next load, without signing in again.
    await user.reload()
    await expect(
      user.getByRole('navigation', { name: 'Main' }).getByRole('link', { name: 'Người dùng' }),
    ).toBeVisible()

    // 6. Signing out ends the session: protected pages send the person to the login page.
    await user.locator('.ui-user-chip').click()
    await user.getByRole('menuitem', { name: 'Đăng xuất' }).click()
    await expect(user).toHaveURL(/\/login/)
    await user.goto('/admin/users')
    await expect(user).toHaveURL(/\/login/)

    // 7. A session that can no longer be refreshed shows the in-place dialog, and "Đăng xuất" leaves cleanly.
    await signIn(user, email, STRONG_PASSWORD)
    await expect(user).toHaveURL(/\/admin\/dashboard/)
    await user.route('**/auth/refresh', (route) =>
      route.fulfill({
        status: 401,
        json: { success: false, errorMessageCode: 'AUTH_REFRESH_INVALID', errorMessage: 'x' },
      }),
    )
    await user.route(/\/api\/users/, (route) =>
      route.fulfill({
        status: 401,
        json: { success: false, errorMessageCode: 'UNAUTHORIZED', errorMessage: 'x' },
      }),
    )
    await user.getByRole('tab', { name: /^Hoạt động/ }).click()
    await expect(user.getByRole('dialog').getByText('Phiên đăng nhập đã hết hạn')).toBeVisible()
    await user.getByRole('dialog').getByRole('button', { name: 'Đăng xuất' }).click()
    await expect(user).toHaveURL(/\/login/)

    await adminContext.close()
    await userContext.close()
  })
})
