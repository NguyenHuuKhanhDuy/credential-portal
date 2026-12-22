import { expect, test, type Page } from '@playwright/test'
import { ADMIN_EMAIL, ADMIN_PASSWORD } from '../helpers'

// Role menu and dialogs, drawn with the design's sample data (mocked API) and compared as element crops.
const THEMES = ['light', 'dark'] as const

const MANAGER = 'a0000000-0000-4000-8000-000000000002'
const STAFF = 'a0000000-0000-4000-8000-000000000005'
const code = (n: number) =>
  [
    'users.view',
    'users.invite',
    'users.edit',
    'users.lock',
    'users.export',
    'roles.view',
    'audit.view',
    'audit.export',
    'users.assign_role',
    'users.reset_credentials',
    'roles.manage',
  ][n]

const ROLES = [
  {
    id: 'a0000000-0000-4000-8000-000000000001',
    name: 'Quản trị viên',
    description: 'Toàn quyền hệ thống',
    audience: 'both',
    mark: 'QT',
    tint: 1,
    isSystem: true,
    isDefault: false,
    memberCount: 3,
    permissionCount: 24,
  },
  {
    id: MANAGER,
    name: 'Quản lý',
    description: 'Quản lý người dùng và dữ liệu trong phạm vi phòng ban của mình.',
    audience: 'both',
    mark: 'QL',
    tint: 2,
    isSystem: false,
    isDefault: false,
    memberCount: 14,
    permissionCount: 11,
  },
  {
    id: 'a0000000-0000-4000-8000-000000000003',
    name: 'Trưởng nhóm',
    description: '',
    audience: 'both',
    mark: 'TN',
    tint: 3,
    isSystem: false,
    isDefault: false,
    memberCount: 22,
    permissionCount: 9,
  },
  {
    id: 'a0000000-0000-4000-8000-000000000004',
    name: 'Kế toán',
    description: '',
    audience: 'both',
    mark: 'KT',
    tint: 4,
    isSystem: false,
    isDefault: false,
    memberCount: 9,
    permissionCount: 6,
  },
  {
    id: STAFF,
    name: 'Nhân viên',
    description: '',
    audience: 'staff',
    mark: 'NV',
    tint: 5,
    isSystem: false,
    isDefault: true,
    memberCount: 196,
    permissionCount: 3,
  },
  {
    id: 'a0000000-0000-4000-8000-000000000006',
    name: 'Chỉ xem',
    description: '',
    audience: 'both',
    mark: 'CX',
    tint: 6,
    isSystem: false,
    isDefault: false,
    memberCount: 4,
    permissionCount: 4,
  },
]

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
  await page.route('**/api/roles', async (route) => {
    if (route.request().method() !== 'GET') {
      await route.fallback()
      return
    }
    await route.fulfill({ json: { success: true, data: ROLES } })
  })
  await page.route(/\/api\/roles\/[0-9a-f-]{36}$/, async (route) => {
    if (route.request().method() !== 'GET') {
      await route.fallback()
      return
    }
    const id = route.request().url().split('/').pop()
    const role = ROLES.find((r) => r.id === id)
    await route.fulfill({
      json: {
        success: true,
        data: {
          ...role,
          requiresTwoFactor: false,
          permissions: Array.from({ length: role?.permissionCount ?? 0 }, (_, i) => ({
            code: code(i % 11),
            scope: null,
          })).slice(0, 11),
        },
      },
    })
  })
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
  test.describe(`role dialogs (${theme})`, () => {
    test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')

    test('menu', async ({ page }) => {
      await prepare(page, theme)
      await page.goto('/admin/roles')
      await page.getByRole('button', { name: 'Thao tác cho vai trò Quản lý' }).click()
      await page.getByRole('menuitem', { name: 'Đặt làm vai trò mặc định' }).hover()
      await settle(page)
      await page.getByRole('menuitem', { name: 'Đặt làm vai trò mặc định' }).hover()
      await expect(page.getByRole('menu')).toHaveScreenshot(`role-menu-${theme}-vi.png`)
    })

    test('create', async ({ page }) => {
      await prepare(page, theme)
      await page.goto('/admin/roles')
      await page.getByRole('button', { name: 'Tạo vai trò' }).click()
      await page.getByRole('dialog').waitFor()
      await settle(page)
      await expect(page.getByRole('dialog')).toHaveScreenshot(`role-create-${theme}-vi.png`)
    })

    test('create with a taken name', async ({ page }) => {
      await prepare(page, theme)
      await page.goto('/admin/roles')
      await page.getByRole('button', { name: 'Tạo vai trò' }).click()
      const dialog = page.getByRole('dialog')
      await dialog.getByLabel(/Tên vai trò/).fill('Quản lý')
      await dialog.getByLabel(/Mô tả/).fill('Quản lý kho, duyệt phiếu nhập xuất trong chi nhánh.')
      await dialog.getByRole('button', { name: 'Cả hai site' }).click()
      await dialog.getByLabel('Quyền ban đầu').selectOption({ label: 'Sao chép quyền từ Trưởng nhóm' })
      await dialog.getByRole('button', { name: 'Tạo vai trò' }).click()
      await expect(dialog.getByText('Đã có vai trò tên “Quản lý”. Chọn tên khác.')).toBeVisible()
      await settle(page)
      await expect(dialog).toHaveScreenshot(`role-create-error-${theme}-vi.png`)
    })

    test('edit', async ({ page }) => {
      await prepare(page, theme)
      await page.goto(`/admin/roles/${MANAGER}`)
      await page.getByRole('button', { name: 'Thêm thao tác' }).click()
      await page.getByRole('menuitem', { name: /^Sửa tên/ }).click()
      const dialog = page.getByRole('dialog')
      await dialog.getByRole('button', { name: 'Chỉ site nhân viên' }).click()
      await expect(dialog.getByText('14 người sẽ không vào được trang quản trị')).toBeVisible()
      await settle(page)
      await expect(dialog).toHaveScreenshot(`role-edit-${theme}-vi.png`)
    })

    test('delete a role with members', async ({ page }) => {
      await prepare(page, theme)
      await page.goto(`/admin/roles/${MANAGER}`)
      await page.getByRole('button', { name: 'Thêm thao tác' }).click()
      await page.getByRole('menuitem', { name: /^Xoá vai trò/ }).click()
      const dialog = page.getByRole('dialog')
      await expect(dialog.getByRole('button', { name: 'Xoá và chuyển 14 người' })).toBeDisabled()
      await dialog.getByLabel(/Gõ/).focus()
      await settle(page)
      await expect(dialog).toHaveScreenshot(`role-delete-${theme}-vi.png`)
      await dialog.getByLabel(/Gõ/).fill('Quản lý')
      await expect(dialog.getByRole('button', { name: 'Xoá và chuyển 14 người' })).toBeEnabled()
    })

    test('delete the default role', async ({ page }) => {
      await prepare(page, theme)
      await page.goto('/admin/roles')
      await page.getByRole('button', { name: 'Thao tác cho vai trò Nhân viên' }).click()
      await page.getByRole('menuitem', { name: /^Xoá vai trò/ }).click()
      const dialog = page.getByRole('dialog')
      await expect(dialog.getByText('Chưa xoá được vai trò “Nhân viên”')).toBeVisible()
      await settle(page)
      await expect(dialog).toHaveScreenshot(`role-delete-default-${theme}-vi.png`)
    })
  })
}
