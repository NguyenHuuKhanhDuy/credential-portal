import { expect, test, type Page } from '@playwright/test'
import { ADMIN_EMAIL, ADMIN_PASSWORD } from '../helpers'

// Quick search, bell panel and the account pages drawn with the design's sample data (mocked API).
const THEMES = ['light', 'dark'] as const
const STYLE = 'e2e/visual/hide-data.css'

const ago = (minutes: number) => new Date(Date.now() - minutes * 60_000).toISOString()

const NOTIFICATIONS = {
  items: [
    {
      id: 'f1000000-0000-4000-8000-000000000001',
      type: 'role_permissions_changed',
      args: { actor: 'Trần Quốc Bảo', role: 'Kế toán' },
      path: '/admin/roles',
      createdAt: ago(5),
      read: false,
    },
    {
      id: 'f1000000-0000-4000-8000-000000000002',
      type: 'invite_accepted',
      args: { user: 'Võ Ngọc Lan' },
      path: '/admin/users',
      createdAt: ago(60),
      read: false,
    },
    {
      id: 'f1000000-0000-4000-8000-000000000003',
      type: 'user_locked',
      args: { user: 'Đặng Hoàng Nam', attempts: '5' },
      path: '/admin/users',
      createdAt: ago(180),
      read: false,
    },
    {
      id: 'f1000000-0000-4000-8000-000000000004',
      type: 'maintenance',
      args: { startsAt: '2025-12-20T15:00:00Z', endsAt: '2025-12-20T16:00:00Z' },
      path: null,
      createdAt: ago(60 * 26),
      read: true,
    },
    {
      id: 'f1000000-0000-4000-8000-000000000005',
      type: 'email_test',
      args: { to: 'minhanh@congty.vn' },
      path: null,
      createdAt: ago(60 * 27),
      read: true,
    },
  ],
  unreadCount: 3,
  total: 5,
  page: 1,
  limit: 5,
}

const SEARCH = {
  groups: [
    {
      kind: 'users',
      items: [
        { id: 'a', label: 'Trần Quốc Bảo', meta: 'bao.tran@congty.vn · Kinh doanh', path: '/admin/users' },
        { id: 'b', label: 'Phan Gia Bảo', meta: 'bao.phan@congty.vn · Vận hành', path: '/admin/users' },
      ],
    },
    {
      kind: 'pages',
      items: [
        { label: 'Bảo mật', meta: 'Cài đặt chung', path: '/admin/settings/security' },
        { label: 'Bảo trì', meta: 'Cài đặt chung', path: '/admin/settings/maintenance' },
      ],
    },
    { kind: 'actions', items: [{ label: 'Đặt lịch bảo trì', path: '/admin/settings/maintenance' }] },
  ],
}

const PREFERENCES = [
  { type: 'role_permissions_changed', mandatory: false, inApp: true, email: false },
  { type: 'user_locked', mandatory: false, inApp: true, email: true },
  { type: 'invite_accepted', mandatory: false, inApp: true, email: false },
  { type: 'settings_changed', mandatory: false, inApp: false, email: false },
  { type: 'maintenance', mandatory: true, inApp: true, email: true },
  { type: 'new_device_login', mandatory: true, inApp: true, email: true },
]

async function prepare(page: Page, theme: 'light' | 'dark'): Promise<void> {
  await page.addInitScript((mode) => localStorage.setItem('portal.theme', mode), theme)
  await page.route('**/me', async (route) => {
    const response = await route.fetch()
    const body = await response.json()
    if (body?.data) {
      body.data.fullName = 'Nguyễn Minh Anh'
      body.data.email = 'minhanh@congty.vn'
      body.data.phoneNumber = '0912 556 301'
      body.data.jobTitle = 'Trưởng phòng công nghệ'
      body.data.department = 'Công nghệ'
      body.data.isDepartmentHead = true
      body.data.roles = ['Quản trị viên']
      body.data.avatarUrl = null
      if (body.data.preferences) {
        body.data.preferences.theme = theme
      }
    }
    await route.fulfill({ response, json: body })
  })
  await page.route(/\/api\/notifications(\?.*)?$/, (route) =>
    route.fulfill({ json: { success: true, data: NOTIFICATIONS } }),
  )
  await page.route(/\/api\/search\?/, (route) => route.fulfill({ json: { success: true, data: SEARCH } }))
  await page.route('**/me/notification-preferences', (route) =>
    route.fulfill({ json: { success: true, data: PREFERENCES } }),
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
}

for (const theme of THEMES) {
  test.describe(`design match, search and account (${theme})`, () => {
    test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')

    test('quick search results', async ({ page }) => {
      await prepare(page, theme)
      await page.keyboard.press('Control+k')
      await page.getByRole('combobox').fill('Bảo')
      await expect(page.getByRole('option', { name: /Phan Gia Bảo/ })).toBeVisible()
      await settle(page)
      await page.mouse.move(1, 1)
      await expect(page.locator('.ui-cmdk')).toHaveScreenshot(`cmdk-results-${theme}-vi.png`)
    })

    test('notification panel', async ({ page }) => {
      await prepare(page, theme)
      await page.getByRole('button', { name: 'Thông báo, 3 mới' }).click()
      const panel = page.locator('.ui-popover')
      await expect(panel.getByText('Trần Quốc Bảo đã sửa quyền của vai trò Kế toán')).toBeVisible()
      await settle(page)
      await page.locator('.ui-notif').first().hover()
      await expect(panel).toHaveScreenshot(`notif-panel-${theme}-vi.png`)
    })

    test('account profile', async ({ page }) => {
      await prepare(page, theme)
      await page.goto('/admin/account/profile')
      await expect(page.getByRole('heading', { name: 'Tài khoản của tôi', level: 1 })).toBeVisible()
      await settle(page)
      await page.mouse.move(1, 1)
      await expect(page).toHaveScreenshot(`account-profile-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('account notifications', async ({ page }) => {
      await prepare(page, theme)
      await page.goto('/admin/account/notifications')
      await expect(page.getByText('Thông báo bảo mật và bảo trì luôn được gửi.')).toBeVisible()
      await settle(page)
      await page.mouse.move(1, 1)
      await expect(page).toHaveScreenshot(`account-notif-${theme}-vi.png`, { stylePath: STYLE })
    })
  })
}

test.describe('search and notification behaviour', () => {
  test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')

  test('Ctrl+K opens the palette, arrows move, Enter opens the page, Esc closes', async ({ page }) => {
    await prepare(page, 'light')
    await page.keyboard.press('Control+k')
    const input = page.getByRole('combobox')
    await expect(input).toBeFocused()
    await input.fill('Bảo')
    await expect(page.getByRole('option').first()).toHaveAttribute('aria-selected', 'true')
    await page.keyboard.press('ArrowDown')
    await expect(page.getByRole('option').nth(1)).toHaveAttribute('aria-selected', 'true')
    await page.getByRole('option', { name: /Bảo mật/ }).click()
    await expect(page).toHaveURL(/\/admin\/settings\/security$/)
    await page.keyboard.press('Control+k')
    await page.keyboard.press('Escape')
    await expect(page.getByRole('combobox', { name: /Tìm người/ })).toHaveCount(0)
  })

  test('the palette shows an empty state and remembers what was opened', async ({ page }) => {
    await prepare(page, 'light')
    await page.route(/\/api\/search\?q=zzz/, (route) =>
      route.fulfill({ json: { success: true, data: { groups: [] } } }),
    )
    await page.keyboard.press('Control+k')
    await page.getByRole('combobox').fill('zzz')
    await expect(page.getByText('Không có kết quả cho “zzz”')).toBeVisible()
    await page.getByRole('combobox').fill('Bảo')
    await page.getByRole('option', { name: /Bảo trì/ }).click()
    await page.keyboard.press('Control+k')
    await expect(page.getByText('Gần đây')).toBeVisible()
    await expect(page.getByRole('option', { name: /Bảo trì/ })).toBeVisible()
  })

  test('opening a notification marks it read and goes to its page', async ({ page }) => {
    await prepare(page, 'light')
    const read: string[] = []
    await page.route(/\/api\/notifications\/[^/]+\/read$/, (route) => {
      read.push(route.request().url())
      return route.fulfill({ json: { success: true } })
    })
    await page.getByRole('button', { name: 'Thông báo, 3 mới' }).click()
    await page.getByText('Võ Ngọc Lan đã nhận lời mời và đăng nhập lần đầu').click()
    await expect(page).toHaveURL(/\/admin\/users/)
    expect(read).toHaveLength(1)
  })

  test('the full list groups by day and the account menu leads to the account page', async ({ page }) => {
    await prepare(page, 'light')
    await page.goto('/admin/notifications')
    await expect(page.getByRole('heading', { name: 'Hôm nay' })).toBeVisible()
    await page
      .getByRole('button', { name: /Nguyễn Minh Anh/ })
      .first()
      .click()
    await page.getByRole('menuitem', { name: 'Tài khoản của tôi' }).click()
    await expect(page).toHaveURL(/\/admin\/account\/profile$/)
  })

  test('a mandatory notification type cannot be switched off', async ({ page }) => {
    await prepare(page, 'light')
    await page.goto('/admin/account/notifications')
    await expect(page.getByLabel('Bảo trì hệ thống · trong app')).toBeDisabled()
    await expect(page.getByLabel('Bảo trì hệ thống · trong app')).toBeChecked()
  })
})
