import { expect, test, type Locator, type Page } from '@playwright/test'
import { ADMIN_EMAIL, ADMIN_PASSWORD } from './helpers'

// A dialog taller than the window keeps its header and footer on screen; only the body scrolls and the footer hints at it.
const HEIGHT = 700
const USER = 'e0000000-0000-4000-8000-000000000001'

const ROLES = [
  { id: 'a0000000-0000-4000-8000-000000000010', name: 'Nhân viên', mark: 'NV', tint: 5, audience: 'staff' },
  {
    id: 'a0000000-0000-4000-8000-000000000011',
    name: 'Quản trị viên',
    mark: 'QT',
    tint: 1,
    audience: 'both',
    requiresTwoFactor: true,
  },
  { id: 'a0000000-0000-4000-8000-000000000012', name: 'Marketing', mark: 'MA', tint: 3, audience: 'staff' },
].map((role) => ({
  isDefault: false,
  isSystem: false,
  memberCount: 1,
  permissionCount: 5,
  permissionTotal: 23,
  ...role,
}))

function detail(roleIndex: number) {
  return {
    id: USER,
    email: 'duy@congty.vn',
    fullName: 'Nguyễn Hữu Khánh Duy',
    status: 'Active',
    lastActiveAt: new Date().toISOString(),
    joinedAt: '2025-03-04T05:00:00Z',
    roles: [{ id: ROLES[roleIndex].id, name: ROLES[roleIndex].name, tint: ROLES[roleIndex].tint }],
    dataScope: 'department',
    siteAccess: 'both',
    twoFactorEnabled: false,
    activityCount: 3,
  }
}

async function signIn(page: Page): Promise<void> {
  await page.goto('/login')
  await page.getByLabel('Email công ty').fill(ADMIN_EMAIL)
  await page.locator('#login-password').fill(ADMIN_PASSWORD)
  await page.getByRole('button', { name: 'Đăng nhập' }).click()
  await expect(page).toHaveURL(/\/admin\//)
}

async function mockRoleScreens(page: Page, roleIndex: number): Promise<void> {
  await page.route(new RegExp(`/api/users/${USER}/detail$`), (route) =>
    route.fulfill({ json: { success: true, data: detail(roleIndex) } }),
  )
  await page.route(new RegExp(`/api/users/${USER}/security$`), (route) =>
    route.fulfill({
      json: {
        success: true,
        data: { twoFactorEnabled: false, failedLoginsLast30Days: 0, sessions: [] },
      },
    }),
  )
  await page.route(/\/api\/roles(\?.*)?$/, (route) =>
    route.fulfill({
      json: {
        success: true,
        data: ROLES,
        paging: { page: 1, limit: 50, totalItem: ROLES.length, totalPage: 1 },
      },
    }),
  )
}

/** The dialog's footer must sit inside the window, whatever its height. */
async function expectFooterOnScreen(dialog: Locator): Promise<void> {
  const box = await dialog.locator('.ui-dialog__footer').boundingBox()
  expect(box).not.toBeNull()
  expect((box?.y ?? 0) + (box?.height ?? 0)).toBeLessThanOrEqual(HEIGHT)
  expect(box?.y ?? 0).toBeGreaterThanOrEqual(0)
}

/** Scrolls the body to its end: the "more below" hint goes away and the header gets its rule. */
async function expectScrollHints(dialog: Locator): Promise<void> {
  const body = dialog.locator('.ui-dialog__body')
  const scrollable = await body.evaluate((el) => el.scrollHeight > el.clientHeight + 1)
  if (!scrollable) {
    await expect(body).not.toHaveClass(/has-more/)
    return
  }
  await expect(body).toHaveClass(/has-more/)
  await expect(dialog.locator('.ui-dialog__more')).toBeVisible()
  await body.evaluate((el) => {
    el.scrollTop = el.scrollHeight
  })
  await expect(body).not.toHaveClass(/has-more/)
  await expect(body).toHaveClass(/is-scrolled/)
  await expect(dialog.locator('.ui-dialog__more')).toBeHidden()
}

test.describe('dialogs in a short window', () => {
  test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')
  test.use({ viewport: { width: 1280, height: HEIGHT } })

  test('role change: raising to an admin role warns below the fold and the button stays reachable', async ({
    page,
  }) => {
    await mockRoleScreens(page, 0)
    await signIn(page)
    await page.goto(`/admin/users/${USER}`)
    await page.getByRole('button', { name: 'Đổi vai trò', exact: true }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByRole('radio', { name: /Quản trị viên/ }).click()
    await expectFooterOnScreen(dialog)
    const warning = dialog.getByRole('button', { name: /cảnh báo bên dưới/ })
    await expect(warning).toBeVisible()
    await warning.click()
    await expect(dialog.getByText('Duy chưa bật xác thực 2 lớp')).toBeInViewport()
    await expect(dialog.getByRole('button', { name: /^Đổi sang/ })).toBeEnabled()
    await expectScrollHints(dialog)
  })

  test('role change: lowering to Nhân viên', async ({ page }) => {
    await mockRoleScreens(page, 1)
    await signIn(page)
    await page.goto(`/admin/users/${USER}`)
    await page.getByRole('button', { name: 'Đổi vai trò', exact: true }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByRole('radio', { name: /Nhân viên/ }).click()
    await expectFooterOnScreen(dialog)
    await expect(dialog.getByRole('button', { name: /^Đổi sang Nhân viên/ })).toBeEnabled()
    await expectScrollHints(dialog)
  })

  test('invite dialog', async ({ page }) => {
    await signIn(page)
    await page.goto('/admin/users')
    await page.getByRole('button', { name: 'Mời người dùng' }).click()
    const dialog = page.getByRole('dialog')
    await expect(dialog.getByRole('heading', { name: 'Mời người dùng' })).toBeVisible()
    await expectFooterOnScreen(dialog)
    await expectScrollHints(dialog)
  })

  test('export dialog', async ({ page }) => {
    await signIn(page)
    await page.goto('/admin/users')
    await page.getByRole('button', { name: 'Xuất CSV' }).click()
    const dialog = page.getByRole('dialog')
    await expect(dialog.getByRole('button', { name: 'Tải file CSV' })).toBeVisible()
    await expectFooterOnScreen(dialog)
    await expectScrollHints(dialog)
  })

  test('enable 2FA, step 3 (recovery codes)', async ({ page }) => {
    await page.route('**/me/2fa/setup', (route) =>
      route.fulfill({
        json: {
          success: true,
          data: {
            secretKey: 'JBSWY3DPEHPK3PXPJBSWY3DPEHPK3PXP',
            otpAuthUri: 'otpauth://totp/Portal:admin?secret=JBSWY3DPEHPK3PXP&issuer=Portal',
          },
        },
      }),
    )
    await page.route('**/me/2fa/confirm', (route) =>
      route.fulfill({
        json: {
          success: true,
          data: {
            recoveryCodes: Array.from({ length: 10 }, (_, i) => `ABCD-EF${i}${i}-GH${i}${i}`),
          },
        },
      }),
    )
    await signIn(page)
    await page.goto('/settings/security')
    await page.getByRole('button', { name: 'Bật xác thực 2 lớp' }).click()
    const dialog = page.getByRole('dialog')
    await expect(dialog.getByText('Bước 1 trên 3')).toBeVisible()
    await page.getByRole('button', { name: 'Tiếp tục' }).click()
    await page.locator('.ui-otp input').first().click()
    await page.keyboard.type('123456')
    await expect(dialog.getByText('Bước 3 trên 3')).toBeVisible()
    await expectFooterOnScreen(dialog)
    await expectScrollHints(dialog)
  })
})
