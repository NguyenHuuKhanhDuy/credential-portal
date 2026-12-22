import { expect, test, type Page } from '@playwright/test'
import {
  ADMIN_EMAIL,
  ADMIN_PASSWORD,
  API_LOG,
  STRONG_PASSWORD,
  apiLogin,
  authHeader,
  findEmailLink,
} from './helpers'

// Runs against the real API: the edit dialog and the single-role dialog of a person.
test.describe('edit person and change role', () => {
  test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')

  async function signIn(page: Page): Promise<void> {
    await page.goto('/login')
    await page.getByLabel('Email công ty').fill(ADMIN_EMAIL)
    await page.locator('#login-password').fill(ADMIN_PASSWORD)
    await page.getByRole('button', { name: 'Đăng nhập' }).click()
    await expect(page).toHaveURL(/\/admin\//)
  }

  test('an email that belongs to someone else is refused, and you cannot change your own role', async ({
    page,
    request,
  }) => {
    const token = await apiLogin(request, ADMIN_EMAIL, ADMIN_PASSWORD)
    const stamp = Date.now()
    const email = `sua.${stamp}@congty.vn`
    const invited = await request.post('/api/users/invite', {
      headers: authHeader(token),
      data: { email, fullName: `Sửa Thử ${stamp}`, roleIds: [] },
    })
    expect((await invited.json()).success).toBe(true)

    await signIn(page)
    await page.goto('/admin/users')
    await page.getByRole('textbox', { name: 'Tìm theo tên hoặc email' }).fill(email)
    await expect(page.getByRole('row')).toHaveCount(2)
    await page.getByRole('row').filter({ hasText: email }).getByRole('link').first().click()
    await page.getByRole('button', { name: 'Sửa', exact: true }).click()

    const dialog = page.getByRole('dialog')
    await expect(dialog.getByRole('button', { name: 'Lưu thay đổi' })).toBeDisabled()
    await dialog.getByLabel('Email đăng nhập').fill(ADMIN_EMAIL)
    await dialog.getByRole('button', { name: 'Lưu thay đổi' }).click()
    await expect(dialog.getByText(/Mỗi email chỉ dùng cho một tài khoản|đang thuộc tài khoản/)).toBeVisible()
    await expect(dialog.getByRole('button', { name: 'Lưu thay đổi' })).toBeDisabled()

    await dialog.getByRole('button', { name: 'Huỷ' }).click()

    // Only people who accepted the invite have a role to change; that needs the emailed link.
    if (API_LOG) {
      await expect.poll(() => findEmailLink(email, 'accept-invite'), { timeout: 15_000 }).not.toBeNull()
      const link = new URL(findEmailLink(email, 'accept-invite') ?? '')
      const accepted = await request.post('/auth/accept-invite', {
        data: { token: link.searchParams.get('token'), password: STRONG_PASSWORD },
      })
      expect((await accepted.json()).success).toBe(true)
      await page.reload()
      await page.getByRole('button', { name: 'Đổi vai trò' }).click()
      const roleDialog = page.getByRole('dialog')
      await expect(roleDialog.getByRole('radiogroup', { name: 'Vai trò mới' })).toBeVisible()
      await expect(roleDialog.getByRole('button', { name: 'Đổi vai trò' })).toBeDisabled()
      const radios = roleDialog.getByRole('radio')
      await radios.last().click()
      await expect(roleDialog.getByRole('table')).toBeVisible()
      await roleDialog.getByRole('button', { name: 'Huỷ' }).click()
    }

    // Own detail page: the change-role button is disabled.
    const me = await request.get('/me', { headers: authHeader(token) })
    await page.goto(`/admin/users/${(await me.json()).data.id as string}`)
    await expect(page.getByRole('button', { name: 'Đổi vai trò' })).toBeDisabled()
  })
})
