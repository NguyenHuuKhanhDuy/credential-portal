import { expect, test, type Page } from '@playwright/test'
import { ADMIN_EMAIL, ADMIN_PASSWORD, apiLogin, authHeader } from './helpers'

// Runs against the real API: export dialog, bulk lock with a skipped person, the idle warning and the error toast.
test.describe('bulk actions, export and feedback', () => {
  test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')

  async function signIn(page: Page): Promise<void> {
    await page.goto('/login')
    await page.getByLabel('Email công ty').fill(ADMIN_EMAIL)
    await page.locator('#login-password').fill(ADMIN_PASSWORD)
    await page.getByRole('button', { name: 'Đăng nhập' }).click()
    await expect(page).toHaveURL(/\/admin\//)
  }

  test('the export dialog downloads the chosen people', async ({ page }) => {
    await signIn(page)
    await page.goto('/admin/users')
    await page.getByRole('button', { name: 'Xuất CSV' }).click()
    const dialog = page.getByRole('dialog')
    await expect(dialog.getByRole('radio', { name: /Theo bộ lọc hiện tại/ })).toBeVisible()
    await expect(dialog.getByLabel('Cơ bản')).toBeDisabled()
    await dialog.getByLabel('Bảo mật').check()
    const download = page.waitForEvent('download')
    await dialog.getByRole('button', { name: 'Tải file CSV' }).click()
    expect((await download).suggestedFilename()).toMatch(/^users-.*\.csv$/)
  })

  test('locking someone who has not accepted the invitation is announced as skipped', async ({
    page,
    request,
  }) => {
    const token = await apiLogin(request, ADMIN_EMAIL, ADMIN_PASSWORD)
    const email = `khoa.${Date.now()}@congty.vn`
    const invited = await request.post('/api/users/invite', {
      headers: authHeader(token),
      data: { email, fullName: 'Khoá Thử', roleIds: [] },
    })
    expect((await invited.json()).success).toBe(true)

    await signIn(page)
    await page.goto('/admin/users')
    await page.getByRole('textbox', { name: 'Tìm theo tên hoặc email' }).fill(email)
    await expect(page.getByRole('row')).toHaveCount(2)
    await page.getByRole('checkbox', { name: 'Chọn Khoá Thử' }).check()
    await page
      .getByRole('region', { name: 'Thao tác hàng loạt' })
      .getByRole('button', { name: 'Khoá tài khoản' })
      .click()
    const dialog = page.getByRole('dialog')
    await expect(dialog.getByText(/chưa nhận lời mời nên không khoá được/)).toBeVisible()
    await expect(dialog.getByRole('button', { name: /^Khoá \d+ tài khoản$/ })).toBeDisabled()
  })

  test('the idle warning counts down and "Tiếp tục làm việc" extends the session', async ({ page }) => {
    await signIn(page)
    await page.goto('/admin/users')
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible()
    await page.evaluate(() => {
      window.localStorage.setItem('portal:last-activity', String(Date.now() - (120 * 60_000 - 55_000)))
    })
    const dialog = page.getByRole('dialog')
    await expect(dialog.getByText('Bạn sẽ bị đăng xuất sau')).toBeVisible({ timeout: 15_000 })
    await expect(dialog.getByRole('button', { name: 'Đăng xuất ngay' })).toBeVisible()
    await dialog.getByRole('button', { name: 'Tiếp tục làm việc' }).click()
    await expect(dialog).toBeHidden()
  })

  test('a failed save keeps the form and shows an error toast with "Thử lại" above the dialog', async ({
    page,
    request,
  }) => {
    const token = await apiLogin(request, ADMIN_EMAIL, ADMIN_PASSWORD)
    const stamp = Date.now()
    const email = `loi.${stamp}@congty.vn`
    await request.post('/api/users/invite', {
      headers: authHeader(token),
      data: { email, fullName: `Lỗi Thử ${stamp}`, roleIds: [] },
    })
    await signIn(page)
    await page.goto('/admin/users')
    await page.getByRole('textbox', { name: 'Tìm theo tên hoặc email' }).fill(email)
    await expect(page.getByRole('row')).toHaveCount(2)
    await page.getByRole('row').filter({ hasText: email }).getByRole('link').first().click()
    await page.getByRole('button', { name: 'Sửa', exact: true }).click()

    const dialog = page.getByRole('dialog')
    await dialog.getByLabel('Số điện thoại').fill('0900000000')
    await page.route('**/api/users/*', (route) =>
      route.request().method() === 'PUT' ? route.abort() : route.continue(),
    )
    await dialog.getByRole('button', { name: 'Lưu thay đổi' }).click()
    const toast = page.getByRole('alert').filter({ hasText: 'Chưa lưu được' })
    await expect(toast).toBeVisible()
    await expect(dialog.getByLabel('Số điện thoại')).toHaveValue('0900000000')
    await page.waitForTimeout(6000)
    await expect(toast).toBeVisible()

    await page.unroute('**/api/users/*')
    await toast.getByRole('button', { name: 'Thử lại' }).click()
    await expect(dialog).toBeHidden()
  })

  test('changing the role of several people shows who changes, then a success toast', async ({
    page,
    request,
  }) => {
    const token = await apiLogin(request, ADMIN_EMAIL, ADMIN_PASSWORD)
    const stamp = Date.now()
    for (const n of ['a', 'b']) {
      await request.post('/api/users/invite', {
        headers: authHeader(token),
        data: { email: `vt.${n}.${stamp}@congty.vn`, fullName: `Vai Trò ${n} ${stamp}`, roleIds: [] },
      })
    }
    await signIn(page)
    await page.goto('/admin/users')
    await page.getByRole('textbox', { name: 'Tìm theo tên hoặc email' }).fill(String(stamp))
    await expect(page.getByRole('row')).toHaveCount(3)
    await page.getByRole('checkbox', { name: 'Chọn tất cả' }).check()
    await page
      .getByRole('region', { name: 'Thao tác hàng loạt' })
      .getByRole('button', { name: 'Đổi vai trò' })
      .click()
    const dialog = page.getByRole('dialog')
    await expect(dialog.getByRole('heading', { name: 'Đổi vai trò cho 2 người' })).toBeVisible()
    await expect(dialog.getByRole('row')).toHaveCount(3)
    await dialog.getByRole('button', { name: 'Đổi vai trò 2 người' }).click()
    await expect(page.getByText(/Đã đổi vai trò 2 người sang/)).toBeVisible()
  })
})
