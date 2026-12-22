import { expect, test, type Page } from '@playwright/test'
import { ADMIN_EMAIL, ADMIN_PASSWORD } from '../helpers'

// Audit detail and general settings drawn with the design's sample data (mocked API).
const THEMES = ['light', 'dark'] as const
const STYLE = 'e2e/visual/hide-data.css'

const EVENT = 'e1000000-0000-4000-8000-000000000001'
const ACTOR = 'e2000000-0000-4000-8000-000000000001'
const ROLE = 'e3000000-0000-4000-8000-000000000001'

const AUDIT = {
  id: EVENT,
  at: new Date().toISOString(),
  actorId: ACTOR,
  actorName: 'Nguyễn Minh Anh',
  actorRole: 'Quản trị viên',
  action: 'Update',
  entityType: 'AppRole',
  entityId: ROLE,
  targetName: 'Quản lý',
  summary: 'Sửa quyền vai trò “Quản lý”',
  ipAddress: '113.161.4.22',
  deviceLabel: 'Chrome 131 · Windows 11',
  sessionId: '7a4b2c10-0000-4000-8000-00000000a9b1',
  changes: [
    { field: 'Quyền · Người dùng › Gán vai trò', old: 'Không cấp', new: 'Cấp', secret: false },
    { field: 'Quyền · Đơn nghỉ phép › Duyệt cấp 1', old: 'Cấp', new: 'Không cấp', secret: false },
  ],
}

const ACTORS = [
  { id: ACTOR, name: 'Nguyễn Minh Anh' },
  { id: 'e2000000-0000-4000-8000-000000000004', name: 'Bùi Thanh Tâm' },
]

const auditRow = (index: number, summary: string, entityName: string, targetName: string | null) => ({
  id: `e1000000-0000-4000-8000-00000000010${index}`,
  at: new Date().toISOString(),
  actorId: ACTOR,
  actorName: 'Nguyễn Minh Anh',
  action: 'Update',
  entityType: 'AppRole',
  entityName,
  targetName,
  summary,
  ipAddress: '113.161.4.22',
})

const AUDIT_ROWS = [
  auditRow(1, 'Sửa quyền vai trò', 'Phân quyền', 'Quản lý'),
  auditRow(2, 'Mời người dùng', 'Người dùng', 'lan.vo@congty.vn'),
  auditRow(3, 'Chuyển phòng ban', 'Phòng ban', 'Lê Thu Hà'),
  auditRow(4, 'Sửa cài đặt chung', 'Hệ thống', 'Chính sách mật khẩu'),
  auditRow(5, 'Đăng nhập', 'Bảo mật', null),
  auditRow(6, 'Bật xác thực 2 lớp', 'Bảo mật', 'Lê Thu Hà'),
  auditRow(7, 'Tạo vai trò', 'Phân quyền', 'Chỉ xem'),
  auditRow(8, 'Xoá phòng ban', 'Phòng ban', 'Kho vận'),
]

const auditList = (rows: unknown[], total: number) => ({
  success: true,
  data: rows,
  paging: { page: 1, limit: 20, totalItem: total, totalPage: Math.max(1, Math.ceil(total / 20)) },
})

const role = (index: number, name: string, required: boolean, locked = false) => ({
  roleId: `e4000000-0000-4000-8000-00000000000${index}`,
  name,
  required,
  locked,
})

const SETTINGS = {
  company: {
    name: 'Công ty TNHH [Tên công ty]',
    defaultLanguage: 'vi',
    enabledLanguages: ['vi', 'en'],
    timeZone: 'Asia/Ho_Chi_Minh',
  },
  security: {
    passwordMinLength: 12,
    requireMixedCase: true,
    blockReuse: true,
    blockLeaked: true,
    twoFactorGraceDays: 7,
    idleSignOutMinutes: 30,
  },
  roles: [
    role(1, 'Quản trị viên', true, true),
    role(2, 'Quản lý', true),
    role(3, 'Trưởng nhóm', true),
    role(4, 'Kế toán', true),
    role(5, 'Nhân viên', false),
    role(6, 'Chỉ xem', false),
  ],
  maintenance: { noticeHours: 24, emailOnNotice: true, exemptSystemRoles: true },
  languages: [
    { code: 'vi', users: 217 },
    { code: 'en', users: 31 },
  ],
  activeUsers: 248,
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
  await page.route(new RegExp(`/api/audit-logs/${EVENT}$`), (route) =>
    route.fulfill({ json: { success: true, data: AUDIT } }),
  )
  await page.route(/\/api\/audit-logs\/actors$/, (route) =>
    route.fulfill({ json: { success: true, data: ACTORS } }),
  )
  await page.route(/\/api\/audit-logs(\?.*)?$/, (route) => {
    const url = new URL(route.request().url())
    if (url.searchParams.get('Limit') === '1') {
      return route.fulfill({ json: auditList([AUDIT_ROWS[0]], 1284) })
    }
    if (url.searchParams.get('ActorId')) {
      return route.fulfill({ json: auditList([], 0) })
    }
    if (url.searchParams.get('Search') === 'none') {
      return route.fulfill({ json: auditList([], 0) })
    }
    return route.fulfill({ json: auditList(AUDIT_ROWS, 1284) })
  })
  await page.route(/\/api\/settings$/, (route) => route.fulfill({ json: { success: true, data: SETTINGS } }))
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

for (const theme of THEMES) {
  test.describe(`design match, settings (${theme})`, () => {
    test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')

    test('audit detail', async ({ page }) => {
      await prepare(page, theme)
      await page.goto(`/admin/audit/${EVENT}`)
      await expect(page.getByRole('heading', { name: 'Sửa quyền vai trò “Quản lý”', level: 1 })).toBeVisible()
      await settle(page)
      await expect(page).toHaveScreenshot(`audit-detail-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('audit list', async ({ page }) => {
      await prepare(page, theme)
      await page.goto('/admin/audit')
      await expect(page.getByRole('heading', { name: 'Nhật ký hoạt động', level: 1 })).toBeVisible()
      await expect(page.getByText('Sửa quyền vai trò')).toBeVisible()
      await settle(page)
      await expect(page).toHaveScreenshot(`audit-list-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('audit filtered with no result', async ({ page }) => {
      await prepare(page, theme)
      await page.goto(`/admin/audit?actor=e2000000-0000-4000-8000-000000000004&action=Delete`)
      await expect(page.getByText('Bùi Thanh Tâm không xoá gì trong 7 ngày qua')).toBeVisible()
      await settle(page)
      await expect(page).toHaveScreenshot(`audit-filtered-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('company', async ({ page }) => {
      await prepare(page, theme)
      await page.goto('/admin/settings/company')
      await expect(page.getByRole('heading', { name: 'Thông tin công ty' })).toBeVisible()
      await settle(page)
      await expect(page).toHaveScreenshot(`settings-company-${theme}-vi.png`, { stylePath: STYLE })
    })

    async function editSecurity(page: Page): Promise<void> {
      await page.goto('/admin/settings/security')
      await page.getByLabel('Tự đăng xuất', { exact: true }).selectOption({ label: '2 giờ' })
      await page.getByLabel('Bắt buộc 2FA cho Quản lý').click()
      await expect(page.getByRole('button', { name: '2 thay đổi chưa lưu' })).toBeVisible()
    }

    test('security with an unsaved change', async ({ page }) => {
      await page.setViewportSize({ width: 1440, height: 1180 })
      await prepare(page, theme)
      await editSecurity(page)
      await settle(page)
      await expect(page).toHaveScreenshot(`settings-security-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('leaving settings with unsaved changes', async ({ page }) => {
      await prepare(page, theme)
      await editSecurity(page)
      await page.getByRole('link', { name: 'Người dùng' }).first().click()
      await expect(page.getByRole('dialog', { name: 'Rời trang khi chưa lưu?' })).toBeVisible()
      await settle(page)
      await expect(page).toHaveScreenshot(`settings-leave-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('maintenance with an unsaved schedule', async ({ page }) => {
      await page.setViewportSize({ width: 1440, height: 1120 })
      await prepare(page, theme)
      await page.goto('/admin/settings/maintenance')
      await page.getByLabel('Bắt đầu', { exact: true }).fill('20/12/2026 · 22:00')
      await page.getByLabel('Kết thúc dự kiến').fill('20/12/2026 · 23:00')
      await page
        .getByLabel('Lời nhắn')
        .fill('Hệ thống tạm ngừng trong thời gian này, hãy lưu công việc trước 22:00.')
      await page.getByLabel('Lời nhắn').blur()
      await expect(page.getByRole('button', { name: /thay đổi chưa lưu/ })).toBeVisible()
      await settle(page)
      await expect(page).toHaveScreenshot(`settings-maint-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('maintenance banner', async ({ page }) => {
      await prepare(page, theme)
      await page.route('**/system/status', (route) =>
        route.fulfill({
          json: {
            success: true,
            data: {
              inMaintenance: false,
              maintenance: {
                startsAt: '2025-12-20T15:00:00Z',
                endsAt: '2025-12-20T16:00:00Z',
                message: 'Hệ thống tạm ngừng trong thời gian này, hãy lưu công việc trước 22:00.',
              },
            },
          },
        }),
      )
      await page.goto('/admin/users')
      const banner = page.locator('main .ui-banner').first()
      await expect(banner).toBeVisible()
      await settle(page)
      await expect(banner).toHaveScreenshot(`maint-banner-${theme}-vi.png`)
    })
  })
}

test.describe('settings behaviour', () => {
  test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')

  test('maintenance times are validated before saving', async ({ page }) => {
    await prepare(page, 'light')
    await page.goto('/admin/settings/maintenance')
    await page.getByLabel('Bắt đầu', { exact: true }).fill('20/12/2026 · 23:00')
    await page.getByLabel('Kết thúc dự kiến').fill('20/12/2026 · 22:00')
    await expect(page.getByText('Giờ kết thúc phải sau giờ bắt đầu')).toBeVisible()
    await expect(page.getByRole('button', { name: 'Lên lịch bảo trì' })).toBeDisabled()
    await page.getByLabel('Bắt đầu', { exact: true }).fill('muộn')
    await expect(page.getByText('Nhập theo dạng 20/12/2026 · 22:00').first()).toBeVisible()
  })

  test('the sidebar brand follows the company settings', async ({ page }) => {
    await prepare(page, 'light')
    await page.route('**/system/status', (route) =>
      route.fulfill({
        json: { success: true, data: { inMaintenance: false, company: { name: 'Công ty Thử Nghiệm' } } },
      }),
    )
    await page.goto('/admin/users')
    const brand = page.locator('.ui-sidebar .ui-brand')
    await expect(brand.locator('.ui-brand__name')).toHaveText('Công ty Thử Nghiệm')
    await expect(brand.locator('.ui-brand__mark')).toHaveText('C')
  })

  test('the last known company is shown before the API answers', async ({ page }) => {
    await prepare(page, 'light')
    await page.addInitScript(() =>
      localStorage.setItem('portal.brand', JSON.stringify({ name: 'Công ty Đã Lưu', logo: null })),
    )
    await page.route('**/system/status', () => new Promise(() => undefined))
    await page.goto('/admin/users')
    await expect(page.locator('.ui-sidebar .ui-brand__name')).toHaveText('Công ty Đã Lưu')
    await expect(page.locator('.ui-sidebar .ui-brand__mark')).toHaveText('C')
  })

  test('the banner can be hidden until the last hour', async ({ page }) => {
    await prepare(page, 'light')
    const soon = new Date(Date.now() + 5 * 3_600_000)
    await page.route('**/system/status', (route) =>
      route.fulfill({
        json: {
          success: true,
          data: {
            inMaintenance: false,
            maintenance: {
              startsAt: soon.toISOString(),
              endsAt: new Date(soon.getTime() + 3_600_000).toISOString(),
              message: 'Lưu việc trước giờ bảo trì.',
            },
          },
        },
      }),
    )
    await page.goto('/admin/users')
    const banner = page.locator('main .ui-banner').first()
    await expect(banner).toBeVisible()
    await banner.getByRole('button', { name: 'Ẩn thông báo bảo trì' }).click()
    await expect(page.locator('main .ui-banner')).toHaveCount(0)
  })
})

for (const theme of THEMES) {
  test.describe(`design match, settings nav flyout (${theme})`, () => {
    test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')

    test('collapsed sidebar opens the settings pages in a flyout', async ({ page }) => {
      await page.addInitScript(() => localStorage.setItem('portal.nav.collapsed', '1'))
      await prepare(page, theme)
      await page.goto('/admin/users')
      await page.getByRole('button', { name: 'Cài đặt chung' }).hover()
      const flyout = page.locator('.ui-nav__flyout')
      await expect(flyout.getByRole('menuitem', { name: 'Bảo trì' })).toBeVisible()
      await settle(page)
      await expect(flyout).toHaveScreenshot(`nav-flyout-${theme}-vi.png`)
    })
  })
}

test.describe('settings in the sidebar', () => {
  test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')

  test('the group is closed by default, opens without leaving the page, and stays open on its pages', async ({
    page,
  }) => {
    await prepare(page, 'light')
    await page.goto('/admin/users')
    const parent = page.getByRole('button', { name: 'Cài đặt chung' })
    await expect(parent).toHaveAttribute('aria-expanded', 'false')
    await parent.click()
    await expect(page).toHaveURL(/\/admin\/users/)
    await expect(parent).toHaveAttribute('aria-expanded', 'true')

    await page.getByRole('link', { name: 'Bảo mật' }).click()
    await expect(page).toHaveURL(/\/admin\/settings\/security$/)
    await expect(page.getByRole('heading', { name: 'Bảo mật', level: 1 })).toBeVisible()
    await expect(page.getByRole('link', { name: 'Bảo mật' })).toHaveAttribute('aria-current', 'page')
    await expect(parent).toHaveClass(/has-current/)
    await expect(page.locator('.ui-crumbs')).toContainText('Cài đặt chung')

    await page.reload()
    await expect(parent).toHaveAttribute('aria-expanded', 'true')
    await page.goto('/admin/users')
    await expect(parent).toHaveAttribute('aria-expanded', 'true')
    await parent.click()
    await page.reload()
    await expect(page.getByRole('button', { name: 'Cài đặt chung' })).toHaveAttribute(
      'aria-expanded',
      'false',
    )
  })
})
