import { expect, test, type Page } from '@playwright/test'
import { ADMIN_EMAIL, ADMIN_PASSWORD } from './helpers'

// Runs against the real API: the nine fixed templates are listed, one is edited as HTML, checked, saved, tested and restored.
test.describe('email templates', () => {
  test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')

  async function signIn(page: Page): Promise<void> {
    await page.goto('/login')
    await page.getByLabel('Email công ty').fill(ADMIN_EMAIL)
    await page.locator('#login-password').fill(ADMIN_PASSWORD)
    await page.getByRole('button', { name: 'Đăng nhập' }).click()
    await expect(page).toHaveURL(/\/admin\//)
  }

  test('lists the nine fixed templates under General settings', async ({ page }) => {
    await signIn(page)
    await page.goto('/admin/settings/company')
    await page.getByRole('link', { name: 'Mẫu email' }).first().click()
    await expect(page).toHaveURL(/\/admin\/settings\/email-templates$/)
    await expect(page.getByRole('heading', { name: 'Mẫu email', level: 1 })).toBeVisible()
    await expect(page.locator('tbody tr')).toHaveCount(9)
    await expect(page.getByText('Tắt được', { exact: true })).toHaveCount(2)
    await expect(page.getByRole('link', { name: 'Lời mời tham gia' })).toBeVisible()
  })

  test('edit HTML: flags mistakes with line numbers, previews, saves, sends a test and restores', async ({
    page,
  }) => {
    await signIn(page)
    await page.goto('/admin/settings/email-templates/invitation')
    await expect(page.getByRole('heading', { name: 'Lời mời tham gia', level: 1 })).toBeVisible()
    const subject = page.getByLabel('Tiêu đề email')
    const defaultSubject = await subject.inputValue()
    expect(defaultSubject).toContain('{{nguoi_moi}}')
    const code = page.getByRole('textbox', { name: 'Mã HTML của mẫu' })
    const defaultHtml = await code.inputValue()
    expect(defaultHtml).toContain('{{link_nhan_loi_moi}}')

    await subject.fill('Chào mừng bạn đến với {{ten_cong_ty}}')
    await expect(page.getByText('1 thay đổi chưa lưu · Tiêu đề email Tiếng Việt')).toBeVisible()

    await code.fill(defaultHtml.replace('<h1 ', '<script>alert(1)</script><h1 '))
    await expect(page.getByText(/Dòng \d+: không cho phép thẻ <script>\./)).toBeVisible()
    await expect(page.getByRole('button', { name: 'Lưu mẫu' })).toBeDisabled()

    await code.fill(defaultHtml.replace(/\{\{link_nhan_loi_moi\}\}/g, '{{link_nhan_loi_mo}}'))
    await expect(page.getByText(/Có phải \{\{link_nhan_loi_moi\}\}\?/).first()).toBeVisible()
    await expect(
      page.getByText(/thiếu biến bắt buộc \{\{link_nhan_loi_moi\}\}|Thiếu biến bắt buộc/).first(),
    ).toBeVisible()

    await code.fill(defaultHtml.replace('Xin chào', 'Xin chào bạn'))
    await expect(page.getByText(/lỗi phải sửa/)).toHaveCount(0)
    await page.getByRole('button', { name: '{{vai_tro}}', exact: true }).click()
    await expect(code).toHaveValue(/\{\{vai_tro\}\}/)

    await page.getByRole('button', { name: 'Xem trước' }).click()
    await expect(page.locator('iframe[title="Bản xem trước của email"]')).toBeVisible()
    await page.getByRole('button', { name: 'Điện thoại' }).click()
    await expect(page.locator('.ui-preview-frame--mobile')).toBeVisible()

    await page.getByRole('button', { name: 'Lưu mẫu' }).click()
    await expect(page.getByText('Đã lưu mẫu email')).toBeVisible()
    await expect(page.locator('.ui-title-row').getByText('Đã chỉnh · VI')).toBeVisible()

    await page.reload()
    await expect(page.getByLabel('Tiêu đề email')).toHaveValue('Chào mừng bạn đến với {{ten_cong_ty}}')

    await page.getByRole('button', { name: 'Gửi thử tới tôi' }).click()
    await expect(page.getByText(`Đã gửi thử tới ${ADMIN_EMAIL}`)).toBeVisible()

    await page.getByRole('button', { name: 'Thao tác khác với mẫu' }).click()
    await page.getByRole('menuitem', { name: 'Khôi phục HTML mặc định…' }).click()
    await page.getByRole('dialog').getByRole('button', { name: 'Khôi phục bản Tiếng Việt' }).click()
    await expect(page.getByText('Đã khôi phục về mặc định')).toBeVisible()
    await expect(page.getByLabel('Tiêu đề email')).toHaveValue(defaultSubject)

    await page.getByRole('button', { name: 'Thao tác khác với mẫu' }).click()
    await page.getByRole('menuitem', { name: 'Xem lịch sử sửa trong nhật ký' }).click()
    await expect(page).toHaveURL(/\/admin\/audit\?q=EmailTemplate/)
    await expect(page.getByText('Sửa mẫu email').first()).toBeVisible()
    await expect(page.getByText('Khôi phục mẫu email về mặc định').first()).toBeVisible()
  })

  test('the English tab edits its own copy and previews in English', async ({ page }) => {
    await signIn(page)
    await page.goto('/admin/settings/email-templates/invitation')
    await page.getByRole('tab', { name: 'English' }).click()
    await expect(page.getByLabel('Tiêu đề email')).toHaveValue(/invited you/i)
    await page.getByRole('button', { name: 'Xem trước' }).click()
    await expect(page.locator('.ui-mail-meta dt').first()).toHaveText('Subject')
  })
})
