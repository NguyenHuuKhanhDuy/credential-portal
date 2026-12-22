import { expect, test, type Page } from '@playwright/test'
import { ADMIN_EMAIL, ADMIN_PASSWORD } from './helpers'

// Runs against the real API: import people from a CSV file, then open one of them.
test.describe('users import and detail', () => {
  test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')

  async function signIn(page: Page): Promise<void> {
    await page.goto('/login')
    await page.getByLabel('Email công ty').fill(ADMIN_EMAIL)
    await page.locator('#login-password').fill(ADMIN_PASSWORD)
    await page.getByRole('button', { name: 'Đăng nhập' }).click()
    await expect(page).toHaveURL(/\/admin\//)
  }

  test('import a CSV with a bad row, then open the invited person', async ({ page }) => {
    const stamp = Date.now().toString(36)
    const email = `import.${stamp}@congty.vn`
    const csv = [
      'email,ho_ten,vai_tro,ma_phong',
      `${email},Import ${stamp},,`,
      `khong-hop-le-${stamp},Hỏng ${stamp},,`,
      `role.${stamp}@congty.vn,Sai vai trò,Không có vai trò này,`,
    ].join('\n')
    await signIn(page)
    await page.goto('/admin/users/import')
    await page
      .getByTestId('import-file')
      .setInputFiles({ name: 'moi.csv', mimeType: 'text/csv', buffer: Buffer.from(csv, 'utf8') })

    await expect(page.getByText('3 dòng')).toBeVisible()
    await expect(page.getByText('1 sẽ mời')).toBeVisible()
    await expect(page.getByText('2 lỗi')).toBeVisible()
    await expect(page.getByText('Email không hợp lệ')).toBeVisible()
    await expect(page.getByText('Không có vai trò này').first()).toBeVisible()

    await page.getByRole('button', { name: 'Gửi 1 lời mời' }).click()
    await expect(page.getByText('Đã gửi 1 lời mời.')).toBeVisible()

    await page.getByRole('link', { name: 'Về danh sách người dùng' }).click()
    await page.getByRole('textbox', { name: 'Tìm theo tên hoặc email' }).fill(email)
    await expect(page.getByRole('row')).toHaveCount(2)
    const row = page.getByRole('row').filter({ hasText: email })
    await row.getByRole('link').first().click()
    await expect(page.getByRole('heading', { name: `Import ${stamp}`, level: 1 })).toBeVisible()
    await expect(page.getByText('Chờ chấp nhận').first()).toBeVisible()
    await page.getByRole('tab', { name: 'Bảo mật' }).click()
    await expect(page.getByText('Không có thiết bị nào đang đăng nhập.')).toBeVisible()
  })

  test('the invite dialog reports an email that already has an account', async ({ page }) => {
    await signIn(page)
    await page.goto('/admin/users')
    await page.getByRole('button', { name: 'Mời người dùng' }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByRole('textbox', { name: 'Email' }).fill(`moi.${Date.now()}@congty.vn\n${ADMIN_EMAIL}`)
    await dialog.getByRole('button', { name: 'Gửi 2 lời mời' }).click()
    await expect(dialog.getByText(new RegExp(`Dòng 2: ${ADMIN_EMAIL} đã có tài khoản`))).toBeVisible()
    await expect(dialog.getByRole('button', { name: 'Gửi 2 lời mời' })).toBeDisabled()
  })
})
