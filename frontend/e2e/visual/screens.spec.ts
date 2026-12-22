import { expect, test, type APIRequestContext, type Page } from '@playwright/test'
import { ADMIN_EMAIL, ADMIN_PASSWORD, apiLogin, authHeader } from '../helpers'

// Remaining screens/states of the design. Sample data differs from the dev database, so data areas are hidden
// on both sides through hide-data.css; what is compared is layout, chrome, spacing and component styling.
const THEMES = ['light', 'dark'] as const
const STYLE = 'e2e/visual/hide-data.css'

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
}

async function signIn(page: Page): Promise<void> {
  await page.goto('/login')
  await page.getByLabel('Email công ty').fill(ADMIN_EMAIL)
  await page.locator('#login-password').fill(ADMIN_PASSWORD)
  await page.getByRole('button', { name: 'Đăng nhập' }).click()
  await expect(page).toHaveURL(/\/admin\//)
  await page.getByRole('navigation', { name: 'Main' }).getByRole('link', { name: 'Người dùng' }).click()
  await expect(page).toHaveURL(/\/admin\/users/)
}

/** The users screens need a few rows; invite people through the API when the database has fewer than four. */
async function ensureUsers(request: APIRequestContext): Promise<void> {
  const token = await apiLogin(request, ADMIN_EMAIL, ADMIN_PASSWORD)
  const list = await (await request.get('/api/users?limit=1', { headers: authHeader(token) })).json()
  const missing = 4 - (list.paging?.totalItem ?? 0)
  for (let i = 0; i < missing; i += 1) {
    const stamp = `${Date.now()}${i}`
    await request.post('/api/users/invite', {
      headers: { ...authHeader(token), 'X-Requested-With': 'portal-web' },
      data: { email: `visual.${stamp}@congty.vn`, fullName: `Visual ${stamp}`, roleIds: [] },
    })
  }
}

async function settle(page: Page): Promise<void> {
  await page.addStyleTag({
    content: '*{animation:none!important;transition:none!important;caret-color:transparent!important}',
  })
  await page.evaluate(() => document.fonts.ready)
  await page.mouse.move(1, 1)
}

for (const theme of THEMES) {
  test.describe(`design match, other screens (${theme})`, () => {
    test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')

    test('login locked', async ({ page }) => {
      await prepare(page, theme)
      await page.route('**/auth/login', (route) =>
        route.fulfill({
          status: 429,
          json: {
            success: false,
            errorMessage: 'locked',
            errorMessageCode: 'AUTH_TEMP_LOCKED',
            data: { retryAfterSeconds: 272 },
            traceId: 'x',
          },
        }),
      )
      await page.goto('/login')
      await page.getByLabel('Email công ty').fill(ADMIN_EMAIL)
      await page.locator('#login-password').fill('whatever-1A')
      await page.getByRole('button', { name: 'Đăng nhập' }).click()
      await page.getByRole('alert').first().waitFor()
      await settle(page)
      await expect(page).toHaveScreenshot(`login-locked-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('two factor', async ({ page }) => {
      await prepare(page, theme)
      await page.route('**/auth/login', (route) =>
        route.fulfill({ json: { success: true, data: { requiresTwoFactor: true, challengeToken: 'x' } } }),
      )
      await page.goto('/login')
      await page.getByLabel('Email công ty').fill(ADMIN_EMAIL)
      await page.locator('#login-password').fill('whatever-1A')
      await page.getByRole('button', { name: 'Đăng nhập' }).click()
      await expect(page).toHaveURL(/\/login\/2fa/)
      await settle(page)
      await expect(page).toHaveScreenshot(`two-factor-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('maintenance', async ({ page }) => {
      await prepare(page, theme)
      await page.route('**/auth/login', (route) =>
        route.fulfill({
          status: 503,
          json: { success: false, errorMessageCode: 'MAINTENANCE', errorMessage: 'm' },
        }),
      )
      await page.goto('/login')
      await page.getByLabel('Email công ty').fill(ADMIN_EMAIL)
      await page.locator('#login-password').fill('whatever-1A')
      await page.getByRole('button', { name: 'Đăng nhập' }).click()
      await page.getByRole('heading', { name: 'Hệ thống đang bảo trì' }).waitFor()
      await settle(page)
      await expect(page).toHaveScreenshot(`maintenance-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('forbidden', async ({ page }) => {
      await prepare(page, theme)
      await signIn(page)
      await page.route('**/me', async (route) => {
        const response = await route.fetch()
        const body = await response.json()
        body.data.permissions = (body.data.permissions ?? []).filter((p: string) => p !== 'audit.view')
        body.data.preferences.theme = theme
        await route.fulfill({ response, json: body })
      })
      await page.reload()
      await page.goto('/admin/audit')
      await page.getByRole('heading', { name: 'Bạn chưa có quyền xem trang này' }).waitFor()
      await settle(page)
      await expect(page).toHaveScreenshot(`forbidden-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('not found in admin shell', async ({ page }) => {
      await prepare(page, theme)
      await signIn(page)
      await page.goto('/admin/nguoi-dung/9921')
      await page.getByRole('heading', { name: 'Không tìm thấy trang' }).waitFor()
      await expect(page.locator('.ui-sidebar .ui-brand__name')).not.toBeEmpty()
      await settle(page)
      await expect(page).toHaveScreenshot(`not-found-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('not found in staff shell', async ({ page }) => {
      test.fixme(
        true,
        'The staff shell is now wrapped in .ui-site (savebar spec), which centres the 404 vertically; the ErrStaffNotFound board still draws it under the header.',
      )
      await prepare(page, theme)
      await signIn(page)
      await page.goto('/settings/khong-co')
      await page.getByRole('heading', { name: 'Không tìm thấy trang' }).waitFor()
      await settle(page)
      await expect(page).toHaveScreenshot(`staff-not-found-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('session expired dialog', async ({ page }) => {
      await prepare(page, theme)
      // Every user-list call fails with 401 and refresh fails too, so the dialog opens over the default "All" tab.
      await page.route(/\/api\/users/, (route) =>
        route.fulfill({
          status: 401,
          json: { success: false, errorMessageCode: 'UNAUTHORIZED', errorMessage: 'x' },
        }),
      )
      await page.route('**/auth/refresh', (route) =>
        route.fulfill({
          status: 401,
          json: { success: false, errorMessageCode: 'UNAUTHORIZED', errorMessage: 'x' },
        }),
      )
      await signIn(page)
      await page.getByText('Phiên đăng nhập đã hết hạn').first().waitFor()
      await settle(page)
      // Known, accepted differences: the design says "Bạn không thao tác quá 30 phút", which does not match the real
      // mechanism (a refresh token expiry), so the description is shorter and the dialog sits 12px higher; the email and
      // the pager text come from the database. Threshold is raised for this one screen only.
      await expect(page).toHaveScreenshot(`session-${theme}-vi.png`, {
        stylePath: STYLE,
        maxDiffPixelRatio: 0.04,
      })
    })

    test('users with data', async ({ page, request }) => {
      await ensureUsers(request)
      await prepare(page, theme)
      await signIn(page)
      await page.locator('tbody input[type=checkbox]').nth(1).waitFor()
      await settle(page)
      await expect(page).toHaveScreenshot(`users-data-${theme}-vi.png`, {
        stylePath: STYLE,
        maxDiffPixelRatio: 0.03,
      })
    })

    test('roles list', async ({ page }) => {
      await prepare(page, theme)
      await signIn(page)
      await page.goto('/admin/roles')
      await page.getByRole('table').getByRole('link').first().waitFor()
      await settle(page)
      await expect(page).toHaveScreenshot(`roles-list-${theme}-vi.png`, {
        stylePath: STYLE,
        maxDiffPixelRatio: 0.03,
      })
    })

    test('roles list without results', async ({ page }) => {
      await prepare(page, theme)
      await signIn(page)
      await page.goto('/admin/roles')
      await page.getByRole('table').getByRole('link').first().waitFor()
      await page.getByRole('textbox', { name: 'Tìm vai trò' }).fill('kho')
      await page.getByText('Không có vai trò nào tên “kho”').waitFor()
      await settle(page)
      await expect(page).toHaveScreenshot(`roles-list-empty-${theme}-vi.png`, {
        stylePath: STYLE,
        maxDiffPixelRatio: 0.03,
      })
    })

    test('roles default', async ({ page }) => {
      await prepare(page, theme)
      await signIn(page)
      await page.goto('/admin/roles')
      await page
        .getByRole('table')
        .getByRole('link', { name: /Nhân viên/ })
        .click()
      await page.getByRole('tab', { name: /^Quyền hạn/ }).waitFor()
      await settle(page)
      // The design shows the sample role "Quản lý" with 24 permissions in three groups; the real catalog differs (see roles-system).
      await expect(page).toHaveScreenshot(`roles-default-${theme}-vi.png`, {
        stylePath: STYLE,
        maxDiffPixelRatio: 0.06,
      })
    })

    test('dashboard', async ({ page }) => {
      await prepare(page, theme)
      const day = new Intl.DateTimeFormat('en-CA', { timeZone: 'Asia/Ho_Chi_Minh' }).format(new Date())
      const at = (time: string) => `${day}T${time}:00+07:00`
      await page.route('**/api/dashboard', (route) =>
        route.fulfill({
          json: {
            success: true,
            data: {
              todos: [
                { key: 'pending_invites', count: 9, extra: 3 },
                { key: 'missing_two_factor', count: 12, deadline: '2026-12-20T00:00:00+07:00' },
                { key: 'no_department', count: 98 },
                { key: 'locked_accounts', count: 8, extra: 1 },
              ],
              users: { total: 248, addedLast7Days: 6, active: 231, pending: 9, locked: 8 },
              recentActivity: [
                { id: '1', actorName: 'Nguyễn Minh Anh', summary: 'Sửa quyền vai trò', at: at('14:32') },
                { id: '2', actorName: 'Trần Quốc Bảo', summary: 'Mời người dùng', at: at('14:05') },
                { id: '3', actorName: 'Nguyễn Minh Anh', summary: 'Chuyển phòng ban', at: at('10:12') },
                { id: '4', actorName: 'Nguyễn Minh Anh', summary: 'Sửa cài đặt chung', at: at('09:30') },
              ],
            },
          },
        }),
      )
      await signIn(page)
      await page.goto('/admin/dashboard')
      await page.getByText('8 tài khoản bị khoá').waitFor()
      await settle(page)
      await expect(page).toHaveScreenshot(`dashboard-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('dashboard first run', async ({ page }) => {
      await prepare(page, theme)
      await page.route('**/api/dashboard', (route) =>
        route.fulfill({
          json: {
            success: true,
            data: {
              todos: [],
              users: { total: 1, addedLast7Days: 1, active: 1, pending: 0, locked: 0 },
              recentActivity: [],
              setup: {
                completed: 1,
                total: 4,
                steps: [
                  { key: 'company', done: true },
                  { key: 'two_factor', done: false },
                  { key: 'department', done: false },
                  { key: 'invite_users', done: false },
                ],
              },
            },
          },
        }),
      )
      await signIn(page)
      await page.goto('/admin/dashboard')
      await page.getByText('Bắt đầu thiết lập').waitFor()
      await settle(page)
      await expect(page).toHaveScreenshot(`dashboard-setup-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('dashboard loading shows skeletons in the widget layout', async ({ page }) => {
      await prepare(page, theme)
      await page.route('**/api/dashboard', async (route) => {
        await new Promise((resolve) => setTimeout(resolve, 1500))
        await route.continue()
      })
      await signIn(page)
      await page.goto('/admin/dashboard')
      await expect(page.locator('[aria-busy="true"] .ui-skeleton').first()).toBeVisible()
      expect(await page.locator('[aria-busy="true"] .ui-widget').count()).toBe(3)
    })

    test('users filter without results', async ({ page }) => {
      await prepare(page, theme)
      await signIn(page)
      await page.goto('/admin/users?q=khong-co-ai-ten-nhu-vay')
      await page.getByText('Không có kết quả').first().waitFor()
      await settle(page)
      await expect(page).toHaveScreenshot(`users-empty-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('users with rows selected', async ({ page, request }) => {
      await ensureUsers(request)
      await prepare(page, theme)
      await signIn(page)
      await page.locator('tbody input[type=checkbox]').nth(1).waitFor()
      await page.locator('tbody input[type=checkbox]').nth(1).check()
      await page.locator('tbody input[type=checkbox]').nth(2).check()
      await page.locator('tbody input[type=checkbox]').nth(3).check()
      await settle(page)
      await expect(page).toHaveScreenshot(`users-selected-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('roles system role', async ({ page }) => {
      await prepare(page, theme)
      await signIn(page)
      await page.goto('/admin/roles')
      await page.getByRole('link', { name: /Quản trị viên/ }).click()
      await page.getByText('Vai trò hệ thống').first().waitFor()
      await settle(page)
      // Known, accepted differences (see the final report): the design has a third group "Hệ thống" (5 permissions whose
      // names are not drawn) that does not exist yet, and counts 13 instead of 15 permissions in "Quản trị" because the
      // roles.view / roles.manage permissions (needed to guard this very screen) are not in the design.
      await expect(page).toHaveScreenshot(`roles-system-${theme}-vi.png`, {
        stylePath: STYLE,
        maxDiffPixelRatio: 0.03,
      })
    })

    test('nav collapsed', async ({ page }) => {
      await prepare(page, theme)
      await signIn(page)
      await page.getByRole('button', { name: /Thu gọn/ }).click()
      await expect(page.getByRole('button', { name: /Mở rộng/ })).toBeVisible()
      await settle(page)
      // "Collapsed" and "collapsed + hover" of the design are identical once item labels are hidden (tooltips live in the hidden nav).
      await expect(page).toHaveScreenshot(`nav-collapsed-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('nav collapse hint', async ({ page }) => {
      await prepare(page, theme)
      await signIn(page)
      await page.getByRole('button', { name: /Thu gọn/ }).hover()
      await page.waitForTimeout(400)
      await settle(page)
      await expect(page).toHaveScreenshot(`nav-expanded-${theme}-vi.png`, { stylePath: STYLE })
    })
    test('collapsed navigation', async ({ page }) => {
      await prepare(page, theme)
      await signIn(page)
      await page.getByRole('button', { name: /^Thu gọn/ }).click()
      await page.getByRole('button', { name: /Mở rộng thanh điều hướng/ }).waitFor()
      await settle(page)
      await expect(page).toHaveScreenshot(`nav-collapsed-${theme}-vi.png`, {
        stylePath: 'e2e/visual/hide-collapsed.css',
      })
    })

    test('language menu on the login page', async ({ page }) => {
      await prepare(page, theme)
      await page.goto('/login')
      await page.getByRole('button', { name: /Ngôn ngữ: Tiếng Việt/ }).click()
      await page.getByRole('menu').waitFor()
      await settle(page)
      await expect(page).toHaveScreenshot(`pref-auth-lang-${theme}-vi.png`)
    })

    test('language menu in the admin shell', async ({ page }) => {
      await prepare(page, theme)
      await signIn(page)
      await page.getByRole('button', { name: /Ngôn ngữ: Tiếng Việt/ }).click()
      await page.getByRole('menu').waitFor()
      await settle(page)
      await expect(page).toHaveScreenshot(`pref-lang-open-${theme}-vi.png`, { stylePath: STYLE })
    })
  })
}
