import { expect, test, type Page } from '@playwright/test'
import { ADMIN_EMAIL, ADMIN_PASSWORD } from '../helpers'
import { INVITATION_HTML_EN, INVITATION_HTML_VI } from './email-templates.fixtures'

// Email templates drawn with the design's sample data (mocked API), compared with images rendered from the design files.
const THEMES = ['light', 'dark'] as const
const STYLE = 'e2e/visual/hide-data.css'

const KEYS = [
  'invitation',
  'password_reset',
  'email_change',
  'email_change_notice',
  'two_factor_reset',
  'new_device',
  'account_locked',
  'export_ready',
  'maintenance',
]
const OPTIONAL = ['export_ready', 'maintenance']
const CUSTOMIZED: Record<string, string[]> = {
  invitation: ['vi'],
  new_device: ['vi', 'en'],
  maintenance: ['vi'],
}

const hoursAgo = (hours: number) => new Date(Date.now() - hours * 3_600_000).toISOString()

const LIST = KEYS.map((key) => ({
  key,
  mandatory: !OPTIONAL.includes(key),
  customizedLanguages: CUSTOMIZED[key] ?? [],
  updatedAt: CUSTOMIZED[key] ? hoursAgo(2) : null,
  updatedBy: CUSTOMIZED[key] ? 'Nguyễn Minh Anh' : null,
}))

const SAMPLE = {
  ten_nguoi_nhan: 'Lan',
  nguoi_moi: 'Nguyễn Minh Anh',
  vai_tro: 'Nhân viên',
  phong_ban: 'Nhân sự',
  han_loi_moi: '25/12/2026',
  ten_cong_ty: '[Tên công ty]',
  link_nhan_loi_moi: 'https://portal.congty.vn/invite/8f2c…',
  logo_cong_ty: '<span>B</span>',
}

const SAMPLE_EN = {
  ...SAMPLE,
  vai_tro: 'Staff',
  phong_ban: 'HR',
  han_loi_moi: 'Dec 25, 2026',
  ten_cong_ty: '[Company name]',
}

const DEFAULT_VI = {
  subject: '{{nguoi_moi}} mời bạn vào cổng nội bộ {{ten_cong_ty}}',
  preheader: 'Nhận lời mời trong 7 ngày để tạo mật khẩu.',
  html: INVITATION_HTML_VI,
}
const DEFAULT_EN = {
  subject: '{{nguoi_moi}} invited you to the {{ten_cong_ty}} portal',
  preheader: 'Accept within 7 days to set your password.',
  html: INVITATION_HTML_EN,
}

const DETAIL = {
  key: 'invitation',
  mandatory: true,
  fields: [
    { name: 'subject', limit: 60, required: true, multiline: false },
    { name: 'preheader', limit: 90, required: false, multiline: false },
    { name: 'html', limit: null, required: true, multiline: true },
  ],
  variables: [
    'ten_nguoi_nhan',
    'nguoi_moi',
    'vai_tro',
    'phong_ban',
    'ten_cong_ty',
    'logo_cong_ty',
    'link_nhan_loi_moi',
    'han_loi_moi',
  ],
  required: ['link_nhan_loi_moi', 'han_loi_moi'],
  links: ['link_nhan_loi_moi'],
  rawVariables: ['logo_cong_ty'],
  updatedAt: hoursAgo(2),
  updatedBy: 'Nguyễn Minh Anh',
  languages: [
    {
      language: 'vi',
      text: { fields: DEFAULT_VI },
      default: { fields: DEFAULT_VI },
      customized: true,
      sample: SAMPLE,
    },
    {
      language: 'en',
      text: { fields: DEFAULT_EN },
      default: { fields: DEFAULT_EN },
      customized: false,
      sample: SAMPLE_EN,
    },
  ],
}

async function prepare(page: Page, theme: 'light' | 'dark'): Promise<void> {
  await page.addInitScript((mode) => localStorage.setItem('portal.theme', mode), theme)
  await page.route('**/me', async (route) => {
    const response = await route.fetch()
    const body = await response.json()
    if (body?.data?.preferences) {
      body.data.preferences.theme = theme
    }
    await route.fulfill({ response, json: body })
  })
  await page.route(/\/api\/email-templates$/, (route) =>
    route.fulfill({ json: { success: true, data: LIST } }),
  )
  await page.route(/\/api\/email-templates\/invitation$/, (route) =>
    route.fulfill({ json: { success: true, data: DETAIL } }),
  )
  await page.goto('/login')
  await page.getByLabel('Email công ty').fill(ADMIN_EMAIL)
  await page.locator('#login-password').fill(ADMIN_PASSWORD)
  await page.getByRole('button', { name: 'Đăng nhập' }).click()
  await expect(page).toHaveURL(/\/admin\//)
}

async function settle(page: Page): Promise<void> {
  await page.addStyleTag({
    content: '*{animation:none!important;transition:none!important;caret-color:transparent!important}',
  })
  await page.evaluate(() => document.fonts.ready)
  await page.mouse.move(1, 1)
}

async function openEditor(page: Page, theme: 'light' | 'dark', height: number): Promise<void> {
  await page.setViewportSize({ width: 1440, height })
  await prepare(page, theme)
  await page.goto('/admin/settings/email-templates/invitation')
  await expect(page.getByRole('heading', { name: 'Lời mời tham gia', level: 1 })).toBeVisible()
  await page.getByRole('tab', { name: 'Tiếng Việt' }).click()
}

const code = (page: Page) => page.getByRole('textbox', { name: 'Mã HTML của mẫu' })

// The design's own edited versions of the default invitation.
const EDITED_VI = INVITATION_HTML_VI.replace(
  '<p>Chào {{ten_nguoi_nhan}},</p>',
  '<p>Chào {{ten_nguoi_nhan}}, chào mừng bạn đến với {{ten_cong_ty}}!</p>',
)
const BROKEN_VI = EDITED_VI.replace(
  '<h1 ',
  '<script src="https://cdn.example.com/track.js"></script>\n            <h1 ',
)
  .replace('<a href="{{link_nhan_loi_moi}}"', '<a href="https://portal.congty.vn/invite"')
  .replace('\n              {{link_nhan_loi_moi}}</p>', '\n              https://portal.congty.vn/invite</p>')

async function dirty(page: Page): Promise<void> {
  await code(page).fill(EDITED_VI)
  await code(page).blur()
  await page.locator('.ui-code').evaluate((element) => {
    element.scrollTop = 0
  })
}

for (const theme of THEMES) {
  test.describe(`design match, email templates (${theme})`, () => {
    test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')

    test('list', async ({ page }) => {
      await prepare(page, theme)
      await page.goto('/admin/settings/email-templates')
      await expect(page.getByRole('link', { name: 'Lời mời tham gia' })).toBeVisible()
      await settle(page)
      await expect(page).toHaveScreenshot(`email-tpl-list-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('edit', async ({ page }) => {
      await openEditor(page, theme, 1220)
      await settle(page)
      await expect(page).toHaveScreenshot(`email-tpl-edit-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('edit with unsaved changes', async ({ page }) => {
      await openEditor(page, theme, 1300)
      await dirty(page)
      await expect(page.getByRole('button', { name: /1 thay đổi chưa lưu/ })).toBeVisible()
      await settle(page)
      await expect(page).toHaveScreenshot(`email-tpl-dirty-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('edit with HTML errors', async ({ page }) => {
      await openEditor(page, theme, 1300)
      await code(page).fill(BROKEN_VI)
      await code(page).blur()
      await page.locator('.ui-code').evaluate((element) => {
        element.scrollTop = 0
      })
      await expect(page.getByText(/lỗi phải sửa trước khi lưu/)).toBeVisible()
      await settle(page)
      await expect(page).toHaveScreenshot(`email-tpl-varerror-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('preview', async ({ page }) => {
      await openEditor(page, theme, 1220)
      await page.getByRole('button', { name: 'Xem trước' }).click()
      await expect(page.locator('iframe[title="Bản xem trước của email"]')).toBeVisible()
      await settle(page)
      await expect(page).toHaveScreenshot(`email-tpl-preview-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('English on a phone preview', async ({ page }) => {
      await openEditor(page, theme, 1220)
      await page.getByRole('tab', { name: 'English' }).click()
      await page.getByRole('button', { name: 'Xem trước' }).click()
      await page.getByRole('button', { name: 'Điện thoại' }).click()
      await expect(page.locator('.ui-preview-frame--mobile')).toBeVisible()
      await settle(page)
      await expect(page).toHaveScreenshot(`email-tpl-mobile-en-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('actions menu', async ({ page }) => {
      await openEditor(page, theme, 1220)
      await page.getByRole('button', { name: 'Thao tác khác với mẫu' }).click()
      await expect(page.getByRole('menuitem', { name: 'Khôi phục HTML mặc định…' })).toBeVisible()
      await settle(page)
      await expect(page).toHaveScreenshot(`email-tpl-menu-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('restore dialog', async ({ page }) => {
      await openEditor(page, theme, 1220)
      await page.getByRole('button', { name: 'Thao tác khác với mẫu' }).click()
      await page.getByRole('menuitem', { name: 'Khôi phục HTML mặc định…' }).click()
      await expect(page.getByRole('dialog')).toBeVisible()
      await expect(page.locator('.ui-menu')).toHaveCount(0)
      await settle(page)
      await expect(page).toHaveScreenshot(`email-tpl-restore-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('test email sent', async ({ page }) => {
      await openEditor(page, theme, 1220)
      await page.getByRole('button', { name: 'Xem trước' }).click()
      await page.route(/\/api\/email-templates\/invitation\/vi\/test$/, (route) =>
        route.fulfill({ json: { success: true, data: { sentTo: 'minhanh@congty.vn' } } }),
      )
      await page.getByRole('button', { name: 'Gửi thử tới tôi' }).click()
      await expect(page.getByText('Đã gửi thử tới minhanh@congty.vn')).toBeVisible()
      await settle(page)
      await expect(page).toHaveScreenshot(`email-tpl-testsent-${theme}-vi.png`, { stylePath: STYLE })
    })
  })
}
