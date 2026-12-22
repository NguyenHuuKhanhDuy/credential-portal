import { expect, test, type Page } from '@playwright/test'
import { ADMIN_EMAIL, ADMIN_PASSWORD } from './helpers'

// Runs against the real API: nothing here is saved, every test only edits and then discards or leaves.
test.describe('unsaved changes bar', () => {
  test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')

  async function signIn(page: Page): Promise<void> {
    await page.goto('/login')
    await page.getByLabel('Email công ty').fill(ADMIN_EMAIL)
    await page.locator('#login-password').fill(ADMIN_PASSWORD)
    await page.getByRole('button', { name: 'Đăng nhập' }).click()
    await expect(page).toHaveURL(/\/admin\//)
  }

  async function editIdle(page: Page): Promise<{ before: string; select: ReturnType<Page['getByLabel']> }> {
    await page.goto('/admin/settings/security')
    const select = page.getByLabel('Tự đăng xuất', { exact: true })
    await expect(select).toBeVisible()
    const before = await select.inputValue()
    await select.selectOption(before === '30' ? '480' : '30')
    return { before, select }
  }

  test('the count opens the list of edits and choosing one jumps to the field', async ({ page }) => {
    await signIn(page)
    const { select } = await editIdle(page)
    await expect(page.locator('#set-idle')).toHaveClass(/is-dirty/)

    await page.getByRole('button', { name: '1 thay đổi chưa lưu' }).click()
    const item = page.getByRole('menuitem', { name: /Tự đăng xuất khi không dùng/ })
    await expect(item).toContainText('→')
    await item.click()

    await expect(select).toBeFocused()
    await expect(page.locator('#set-idle')).toHaveClass(/is-flash/)
    await expect(page.locator('#set-idle')).not.toHaveClass(/is-flash/, { timeout: 4000 })
  })

  test('setting a field back to its old value clears the mark and the bar', async ({ page }) => {
    await signIn(page)
    const { before, select } = await editIdle(page)
    await expect(page.getByRole('region', { name: 'Thay đổi chưa lưu' })).toBeVisible()
    await select.selectOption(before)
    await expect(page.locator('#set-idle')).not.toHaveClass(/is-dirty/)
    await expect(page.getByRole('region', { name: 'Thay đổi chưa lưu' })).toHaveCount(0)
  })

  test('leaving the page asks first and offers stay, discard and save', async ({ page }) => {
    await signIn(page)
    await editIdle(page)

    await page.getByRole('link', { name: 'Người dùng' }).first().click()
    const dialog = page.getByRole('dialog', { name: 'Rời trang khi chưa lưu?' })
    await expect(dialog).toBeVisible()
    await expect(dialog.locator('.ui-dialog__changes li')).toHaveCount(1)
    await expect(dialog.getByRole('button', { name: 'Lưu và rời đi' })).toBeVisible()

    await dialog.getByRole('button', { name: 'Ở lại' }).click()
    await expect(page).toHaveURL(/\/admin\/settings\/security$/)

    await page.getByRole('link', { name: 'Người dùng' }).first().click()
    await page.getByRole('dialog').getByRole('button', { name: 'Bỏ thay đổi và rời đi' }).click()
    await expect(page).toHaveURL(/\/admin\/users/)
  })

  test('the staff profile marks the edited field and the bar goes away on discard', async ({ page }) => {
    await signIn(page)
    await page.goto('/settings/profile')
    const phone = page.getByLabel('Số điện thoại')
    const before = await phone.inputValue()
    await phone.fill(before + '1')
    await expect(page.locator('.ui-field.is-dirty')).toHaveCount(1)
    await expect(page.getByRole('button', { name: '1 thay đổi chưa lưu' })).toBeVisible()
    await page.getByRole('button', { name: 'Huỷ thay đổi' }).click()
    await expect(page.getByRole('region', { name: 'Thay đổi chưa lưu' })).toHaveCount(0)
    await expect(phone).toHaveValue(before)
  })
})
