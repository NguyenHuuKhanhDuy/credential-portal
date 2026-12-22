import { expect, test, type Page } from '@playwright/test'
import { ADMIN_EMAIL, ADMIN_PASSWORD } from './helpers'

// Runs against the real API: a settings change is saved, survives a reload and shows up in the activity log with before and after.
test.describe('general settings', () => {
  test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')

  async function signIn(page: Page): Promise<void> {
    await page.goto('/login')
    await page.getByLabel('Email công ty').fill(ADMIN_EMAIL)
    await page.locator('#login-password').fill(ADMIN_PASSWORD)
    await page.getByRole('button', { name: 'Đăng nhập' }).click()
    await expect(page).toHaveURL(/\/admin\//)
  }

  test('company name is saved, persists, and is written to the activity log', async ({ page }) => {
    const name = `Công ty ${Date.now().toString(36)}`
    await signIn(page)
    await page.goto('/admin/settings')
    await expect(page).toHaveURL(/\/admin\/settings\/company$/)

    await page.getByLabel('Tên công ty').fill(name)
    await expect(page.getByText('1 thay đổi chưa lưu')).toBeVisible()
    await page.getByRole('button', { name: 'Lưu thay đổi' }).click()
    await expect(page.getByText('Đã lưu cài đặt')).toBeVisible()

    await page.reload()
    await expect(page.getByLabel('Tên công ty')).toHaveValue(name)

    await page.goto('/admin/audit?q=settings_company')
    await page.getByRole('link', { name: 'Sửa cài đặt công ty' }).first().click()
    await expect(page.getByRole('heading', { name: 'Thay đổi' })).toBeVisible()
    await expect(page.getByRole('cell', { name })).toBeVisible()
  })
})
