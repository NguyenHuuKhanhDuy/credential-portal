import { expect, test, type Page } from '@playwright/test'
import { ADMIN_EMAIL, ADMIN_PASSWORD, apiLogin, authHeader } from './helpers'

// Runs against the real API: the "…" menus of the users list and the detail page, and the filter of the list.
test.describe('row menus and the users filter', () => {
  test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')

  async function signIn(page: Page): Promise<void> {
    await page.goto('/login')
    await page.getByLabel('Email công ty').fill(ADMIN_EMAIL)
    await page.locator('#login-password').fill(ADMIN_PASSWORD)
    await page.getByRole('button', { name: 'Đăng nhập' }).click()
    await expect(page).toHaveURL(/\/admin\//)
  }

  test('a pending row offers the invitation actions and revoking removes the person', async ({
    page,
    request,
  }) => {
    const token = await apiLogin(request, ADMIN_EMAIL, ADMIN_PASSWORD)
    const stamp = Date.now()
    const email = `menu.${stamp}@congty.vn`
    await request.post('/api/users/invite', {
      headers: authHeader(token),
      data: { email, fullName: `Menu Chờ ${stamp}`, roleIds: [] },
    })
    await signIn(page)
    await page.goto('/admin/users')
    await page.getByRole('textbox', { name: 'Tìm theo tên hoặc email' }).fill(email)
    await expect(page.getByRole('row')).toHaveCount(2)
    await page.getByRole('button', { name: /^Thao tác cho/ }).click()

    const menu = page.getByRole('menu')
    await expect(menu.getByRole('menuitem')).toHaveText([
      /Gửi lại lời mời.*hết hạn sau/,
      'Sửa thông tin…',
      'Đổi vai trò…',
      'Thu hồi lời mời…',
    ])
    await menu.getByRole('menuitem', { name: 'Thu hồi lời mời…' }).click()
    await page.getByRole('dialog').getByRole('button', { name: 'Thu hồi lời mời' }).click()
    await expect(page.getByText(/Đã thu hồi lời mời của/)).toBeVisible()
    await expect(page.getByRole('row')).toHaveCount(1)
  })

  test('your own row keeps the actions you cannot use, dimmed, with the reason underneath', async ({
    page,
  }) => {
    await signIn(page)
    await page.goto('/admin/users')
    await page.getByRole('textbox', { name: 'Tìm theo tên hoặc email' }).fill(ADMIN_EMAIL)
    await expect(page.getByRole('row')).toHaveCount(2)
    await page.getByRole('button', { name: /^Thao tác cho/ }).click()

    const menu = page.getByRole('menu')
    await expect(menu.getByRole('menuitem', { name: 'Đổi vai trò…' })).toBeDisabled()
    await expect(menu.getByRole('menuitem', { name: 'Gửi link đặt lại mật khẩu' })).toBeDisabled()
    await expect(menu.getByRole('menuitem', { name: 'Khoá tài khoản…' })).toBeDisabled()
    await expect(menu.getByText(/Không tự đổi vai trò hay khoá chính mình/)).toBeVisible()
    await expect(menu.getByRole('menuitem', { name: 'Sửa thông tin…' })).toBeEnabled()
  })

  test('the filter counts its conditions, shows chips and lives in the URL', async ({ page }) => {
    await signIn(page)
    await page.goto('/admin/users')
    await page.getByRole('button', { name: 'Bộ lọc', exact: true }).click()
    const popover = page.getByRole('dialog', { name: 'Bộ lọc người dùng' })
    await popover.getByRole('radio', { name: 'Chưa bật' }).click()
    await expect(popover.getByRole('button', { name: /^Xem \d+ người$/ })).toBeVisible()
    await popover.getByRole('button', { name: /^Xem \d+ người$/ }).click()

    await expect(page).toHaveURL(/tfa=off/)
    await expect(page.getByRole('button', { name: 'Bộ lọc, đang dùng 1 điều kiện' })).toBeVisible()
    await expect(page.getByText('2FA: Chưa bật')).toBeVisible()

    await page.reload()
    await expect(page.getByText('2FA: Chưa bật')).toBeVisible()

    await page.getByRole('button', { name: 'Xoá bộ lọc' }).click()
    await expect(page).not.toHaveURL(/tfa=/)
    await expect(page.getByText('2FA: Chưa bật')).toHaveCount(0)
  })

  test('the detail page menu keeps only the actions that have no button of their own', async ({ page }) => {
    await signIn(page)
    await page.goto('/admin/users')
    await page.getByRole('textbox', { name: 'Tìm theo tên hoặc email' }).fill(ADMIN_EMAIL)
    await expect(page.getByRole('row')).toHaveCount(2)
    await page.getByRole('row').nth(1).getByRole('link').first().click()
    await page.getByRole('button', { name: 'Thao tác khác với tài khoản' }).click()
    const menu = page.getByRole('menu')
    await expect(menu.getByRole('menuitem', { name: 'Xem hoạt động trong nhật ký' })).toBeVisible()
    await expect(menu.getByRole('menuitem', { name: 'Khoá tài khoản…' })).toHaveCount(0)
  })
})
