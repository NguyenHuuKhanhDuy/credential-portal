import { expect, test, type Page } from '@playwright/test'
import { ADMIN_EMAIL, ADMIN_PASSWORD } from '../helpers'

// User detail, lock, invite and import screens drawn with the design's sample data (mocked API).
// Table rows are hidden by hide-data.css on both sides, so layout, chrome and dialogs are compared.
const THEMES = ['light', 'dark'] as const
const STYLE = 'e2e/visual/hide-data.css'

const USER = 'e0000000-0000-4000-8000-000000000001'
const hoursAgo = (hours: number) => new Date(Date.now() - hours * 3_600_000).toISOString()

const DETAIL = {
  id: USER,
  email: 'bao.tran@congty.vn',
  fullName: 'Trần Quốc Bảo',
  phoneNumber: '0903 412 778',
  jobTitle: 'Trưởng phòng kinh doanh',
  status: 'Active',
  lastActiveAt: hoursAgo(1),
  joinedAt: '2025-03-04T05:00:00Z',
  invitedByName: 'Nguyễn Minh Anh',
  departmentId: 'd0000000-0000-4000-8000-000000000002',
  department: 'Kinh doanh',
  departmentChildCount: 2,
  headOf: ['Kinh doanh'],
  roles: [{ id: 'a0000000-0000-4000-8000-000000000002', name: 'Quản lý', tint: 2 }],
  dataScope: 'department',
  siteAccess: 'both',
  twoFactorEnabled: true,
  activityCount: 32,
}

const SECURITY = {
  twoFactorEnabled: true,
  twoFactorEnabledAt: '2025-03-12T05:00:00Z',
  passwordChangedAt: '2026-11-03T05:00:00Z',
  failedLoginsLast30Days: 0,
  sessions: [
    {
      id: 'c0000000-0000-4000-8000-000000000001',
      deviceLabel: 'Edge · Windows',
      deviceKind: 'desktop',
      location: 'TP.HCM',
      ipAddress: '113.161.4.22',
      lastActiveAt: hoursAgo(1),
    },
    {
      id: 'c0000000-0000-4000-8000-000000000002',
      deviceLabel: 'Safari · iPhone',
      deviceKind: 'mobile',
      location: 'TP.HCM',
      ipAddress: '14.169.2.80',
      lastActiveAt: hoursAgo(26),
    },
  ],
}

const ROLES = ['Nhân viên', 'Trưởng nhóm', 'Kế toán', 'Quản lý', 'Chỉ xem'].map((name, index) => ({
  id: `a0000000-0000-4000-8000-00000000001${index}`,
  name,
  isDefault: index === 0,
  isSystem: false,
  memberCount: 1,
  permissionCount: 1,
  tint: index + 1,
  mark: name.slice(0, 2),
}))
const DEPARTMENTS = ['Kinh doanh', 'Công nghệ', 'Kế toán', 'Nhân sự', 'Vận hành'].map((name, index) => ({
  id: `d0000000-0000-4000-8000-00000000001${index}`,
  name,
}))

function previewRows() {
  const rows: Array<Record<string, unknown>> = []
  for (let i = 0; i < 46; i += 1) {
    rows.push({
      line: i + 2,
      email: `nv${i}@congty.vn`,
      fullName: `Nhân viên ${i}`,
      role: 'Nhân viên',
      department: 'KD',
      jobTitle: '',
      status: 'ready',
      errors: [],
    })
  }
  rows.push({
    line: 48,
    email: 'van.do@congty',
    fullName: 'Đỗ Hải Vân',
    role: 'Nhân viên',
    department: 'KD-MB',
    jobTitle: '',
    status: 'invalid',
    errors: [{ field: 'email', code: 'email_invalid' }],
  })
  rows.push({
    line: 49,
    email: 'phong.ly@congty.vn',
    fullName: 'Lý Thanh Phong',
    role: 'Nhân viên',
    department: 'KD-DL',
    jobTitle: '',
    status: 'invalid',
    errors: [{ field: 'ma_phong', code: 'department_unknown' }],
  })
  rows.push({
    line: 50,
    email: 'duc.tran@congty.vn',
    fullName: 'Trần Minh Đức',
    role: 'Giám sát',
    department: 'VH',
    jobTitle: '',
    status: 'invalid',
    errors: [{ field: 'vai_tro', code: 'role_unknown' }],
  })
  rows.push({
    line: 51,
    email: 'vy.hoang@congty.vn',
    fullName: 'Hoàng Gia Vy',
    role: 'Chỉ xem',
    department: 'BGD',
    jobTitle: '',
    status: 'exists',
    errors: [],
  })
  rows.push({
    line: 52,
    email: 'minh.anh@congty.vn',
    fullName: 'Nguyễn Minh Anh',
    role: 'Quản lý',
    department: 'CN',
    jobTitle: '',
    status: 'exists',
    errors: [],
  })
  return rows
}
const PREVIEW = { totalRows: 51, toInvite: 46, invalid: 3, existing: 2, rows: previewRows() }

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
  await page.route(new RegExp(`/api/users/${USER}/detail$`), (route) =>
    route.fulfill({ json: { success: true, data: DETAIL } }),
  )
  await page.route(new RegExp(`/api/users/${USER}/security$`), (route) =>
    route.fulfill({ json: { success: true, data: SECURITY } }),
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
  await page.route(/\/api\/departments(\?.*)?$/, (route) =>
    route.fulfill({ json: { success: true, data: DEPARTMENTS } }),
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

async function uploadCsv(page: Page): Promise<void> {
  await page.route('**/api/users/import/preview', (route) =>
    route.fulfill({ json: { success: true, data: PREVIEW } }),
  )
  await page.goto('/admin/users/import')
  await page.getByTestId('import-file').setInputFiles({
    name: 'nhan-vien-thang-12.csv',
    mimeType: 'text/csv',
    buffer: Buffer.from('email,ho_ten\n'),
  })
  await expect(page.getByText('nhan-vien-thang-12.csv')).toBeVisible()
}

async function openInvite(page: Page): Promise<void> {
  await page.goto('/admin/users')
  await page.getByRole('button', { name: 'Mời người dùng' }).click()
  const dialog = page.getByRole('dialog')
  await expect(dialog.getByRole('heading', { name: 'Mời người dùng' })).toBeVisible()
  await dialog.getByLabel('Phòng ban').selectOption({ label: 'Kinh doanh' })
}

const SELF_ROLE = { id: 'a0000000-0000-4000-8000-000000000001', name: 'Quản trị viên', tint: 1 }
function listRow(id: string, fullName: string, status: string, extra: Record<string, unknown> = {}) {
  return {
    id,
    email: 'x@congty.vn',
    fullName,
    status,
    roles: [SELF_ROLE],
    twoFactorEnabled: false,
    ...extra,
  }
}
async function mockList(page: Page, rows: Array<Record<string, unknown>>): Promise<void> {
  await page.route(/\/api\/users(\?.*)?$/, (route) =>
    route.fulfill({
      json: {
        success: true,
        data: rows,
        paging: { page: 1, limit: 8, totalItem: rows.length, totalPage: 1 },
      },
    }),
  )
}
// The menu opens on a fractional pixel under its trigger, so glyph edges may differ slightly from the static design.
async function menuCrop(page: Page, hover: string, file: string, tolerance = 0.04): Promise<void> {
  const menu = page.getByRole('menu')
  await expect(menu).toBeVisible()
  await settle(page)
  await menu.getByRole('menuitem', { name: hover }).hover()
  await expect(menu).toHaveScreenshot(file, { maxDiffPixelRatio: tolerance })
}

for (const theme of THEMES) {
  test.describe(`design match, users (${theme})`, () => {
    test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')

    test('user detail, info tab', async ({ page }) => {
      await prepare(page, theme)
      await page.goto(`/admin/users/${USER}`)
      await expect(page.getByRole('heading', { name: 'Trần Quốc Bảo', level: 1 })).toBeVisible()
      await settle(page)
      await expect(page).toHaveScreenshot(`user-detail-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('user detail, security tab', async ({ page }) => {
      await prepare(page, theme)
      await page.goto(`/admin/users/${USER}`)
      await page.getByRole('tab', { name: 'Bảo mật' }).click()
      await expect(page.getByText('Edge · Windows')).toBeVisible()
      await settle(page)
      await expect(page).toHaveScreenshot(`user-security-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('lock dialog', async ({ page }) => {
      await prepare(page, theme)
      await page.goto(`/admin/users/${USER}`)
      await page.getByRole('button', { name: 'Thao tác khác với tài khoản' }).click()
      await page.getByRole('menuitem', { name: 'Khoá tài khoản' }).click()
      const dialog = page.getByRole('dialog')
      await expect(dialog.getByRole('heading', { name: 'Khoá tài khoản Trần Quốc Bảo?' })).toBeVisible()
      const reason = dialog.getByLabel('Lý do')
      await reason.fill('Nghỉ phép dài hạn, tạm khoá theo yêu cầu phòng Nhân sự.')
      await reason.focus()
      // The design's sample count of pending orders has no source in this system, so only the wording differs.
      await dialog.locator('.ui-alert__text').evaluate((el) => {
        el.textContent =
          '6 đơn đang chờ Bảo duyệt sẽ đứng yên. Chọn người duyệt thay ở trang phòng ban nếu cần.'
      })
      await settle(page)
      await expect(dialog).toHaveScreenshot(`user-lock-${theme}-vi.png`)
    })

    test('row menu, active person', async ({ page }) => {
      await prepare(page, theme)
      await mockList(page, [listRow('e1000000-0000-4000-8000-000000000001', 'Trần Quốc Bảo', 'Active')])
      await page.goto('/admin/users')
      await page.getByRole('button', { name: 'Thao tác cho Trần Quốc Bảo' }).click()
      await menuCrop(page, 'Sửa thông tin…', `users-menu-active-${theme}-vi.png`)
    })

    test('row menu, pending person', async ({ page }) => {
      await prepare(page, theme)
      const expires = new Date(Date.now() + 2.5 * 24 * 3_600_000).toISOString()
      await mockList(page, [
        listRow('e1000000-0000-4000-8000-000000000002', 'Võ Ngọc Lan', 'Pending', {
          inviteExpiresAt: expires,
        }),
      ])
      await page.goto('/admin/users')
      await page.getByRole('button', { name: 'Thao tác cho Võ Ngọc Lan' }).click()
      await menuCrop(page, 'Gửi lại lời mời', `users-menu-pending-${theme}-vi.png`)
    })

    test('row menu, locked person', async ({ page }) => {
      await prepare(page, theme)
      await mockList(page, [listRow('e1000000-0000-4000-8000-000000000003', 'Đặng Hoàng Nam', 'Locked')])
      await page.goto('/admin/users')
      await page.getByRole('button', { name: 'Thao tác cho Đặng Hoàng Nam' }).click()
      await expect(page.getByRole('menu').getByRole('menuitem')).toHaveText([
        'Mở trang chi tiết',
        'Mở khoá tài khoản…',
        'Sửa thông tin…',
        'Đổi vai trò…',
      ])
    })

    test('row menu, your own row', async ({ page }) => {
      await prepare(page, theme)
      await page.goto('/admin/users')
      await page.getByRole('textbox', { name: 'Tìm theo tên hoặc email' }).fill(ADMIN_EMAIL)
      await expect(page.getByRole('row')).toHaveCount(2)
      await page.getByRole('button', { name: /^Thao tác cho/ }).click()
      await menuCrop(page, 'Sửa thông tin…', `users-menu-self-${theme}-vi.png`, 0.04)
    })

    test('detail page menu', async ({ page }) => {
      await prepare(page, theme)
      await page.goto(`/admin/users/${USER}`)
      await page.getByRole('button', { name: 'Thao tác khác với tài khoản' }).click()
      await menuCrop(page, 'Đặt lại xác thực 2 lớp…', `user-detail-menu-${theme}-vi.png`)
    })

    test('filter popover', async ({ page }) => {
      await prepare(page, theme)
      const six = ['Quản trị viên', 'Quản lý', 'Trưởng nhóm', 'Kế toán', 'Nhân viên', 'Chỉ xem'].map(
        (name, index) => ({
          id: `a0000000-0000-4000-8000-00000000002${index}`,
          name,
          isDefault: false,
          isSystem: false,
          memberCount: 1,
          permissionCount: 1,
          tint: index + 1,
          mark: name.slice(0, 2),
        }),
      )
      await page.route(/\/api\/roles(\?.*)?$/, (route) =>
        route.fulfill({
          json: { success: true, data: six, paging: { page: 1, limit: 50, totalItem: 6, totalPage: 1 } },
        }),
      )
      await mockList(page, [
        listRow('e1000000-0000-4000-8000-000000000001', 'Lê Thu Hà', 'Active'),
        listRow('e1000000-0000-4000-8000-000000000003', 'Đặng Hoàng Nam', 'Locked'),
      ])
      await page.goto('/admin/users')
      await page.getByRole('button', { name: 'Bộ lọc', exact: true }).click()
      const popover = page.getByRole('dialog', { name: 'Bộ lọc người dùng' })
      await popover.getByLabel('Nhân viên').check()
      await popover.getByRole('radio', { name: 'Chưa bật' }).click()
      await expect(popover.getByRole('button', { name: 'Xem 2 người' })).toBeVisible()
      await settle(page)
      await expect(page.locator('.ui-popover--filter')).toHaveScreenshot(`users-filter-${theme}-vi.png`)
    })

    test('invite dialog', async ({ page }) => {
      await prepare(page, theme)
      await openInvite(page)
      const dialog = page.getByRole('dialog')
      await dialog.getByRole('textbox', { name: 'Email' }).fill('lan.vo@congty.vn\nkhoa.ngo@congty.vn')
      await dialog.getByRole('textbox', { name: 'Email' }).blur()
      await settle(page)
      await expect(dialog).toHaveScreenshot(`user-invite-${theme}-vi.png`)
    })

    test('invite dialog with an existing account', async ({ page }) => {
      await prepare(page, theme)
      await page.route('**/api/users/invite-batch', (route) =>
        route.fulfill({
          json: {
            success: true,
            data: {
              invited: 0,
              errors: [
                { line: 2, email: 'vy.hoang@congty.vn', code: 'email_exists', existingName: 'Hoàng Gia Vy' },
              ],
            },
          },
        }),
      )
      await openInvite(page)
      const dialog = page.getByRole('dialog')
      await dialog.getByRole('textbox', { name: 'Email' }).fill('lan.vo@congty.vn\nvy.hoang@congty.vn')
      await dialog.getByRole('button', { name: 'Gửi 2 lời mời' }).click()
      await expect(
        dialog.getByText('Dòng 2: vy.hoang@congty.vn đã có tài khoản (Hoàng Gia Vy)'),
      ).toBeVisible()
      await dialog.getByRole('textbox', { name: 'Email' }).blur()
      await settle(page)
      await expect(dialog).toHaveScreenshot(`user-invite-error-${theme}-vi.png`)
    })

    test('import preview', async ({ page }) => {
      await prepare(page, theme)
      await uploadCsv(page)
      await settle(page)
      await expect(page).toHaveScreenshot(`import-preview-${theme}-vi.png`, { stylePath: STYLE })
    })
  })
}

test.describe('import behaviour', () => {
  test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')

  test('a file that is not UTF-8 shows the wrong-file state', async ({ page }) => {
    await prepare(page, 'light')
    await page.goto('/admin/users/import')
    await page.getByTestId('import-file').setInputFiles({
      name: 'cu.csv',
      mimeType: 'text/csv',
      buffer: Buffer.from([0x65, 0x6d, 0xff, 0xfe, 0x0a]),
    })
    await expect(page.getByText('Không đọc được file này')).toBeVisible()
    await expect(page.getByText(/không phải UTF-8/)).toBeVisible()
  })

  test('a file with another extension is rejected before upload', async ({ page }) => {
    await prepare(page, 'light')
    await page.goto('/admin/users/import')
    await page.getByTestId('import-file').setInputFiles({
      name: 'danh-sach.xlsx',
      mimeType: 'application/vnd.ms-excel',
      buffer: Buffer.from('x'),
    })
    await expect(page.getByText('Chỉ nhận file .csv.')).toBeVisible()
  })

  test('filter shows only the rows that need a look, and commit reaches the done step', async ({ page }) => {
    await prepare(page, 'light')
    await page.route('**/api/users/import', (route) =>
      route.fulfill({
        json: { success: true, data: { invited: 46, updated: 0, skippedInvalid: 3, skippedExisting: 2 } },
      }),
    )
    await uploadCsv(page)
    await expect(page.locator('tbody tr')).toHaveCount(51)
    await page.getByRole('tab', { name: /Cần xem/ }).click()
    await expect(page.locator('tbody tr')).toHaveCount(5)
    await expect(page.getByText('Email không hợp lệ')).toBeVisible()
    await page.getByRole('button', { name: 'Gửi 46 lời mời' }).click()
    await expect(page.getByText('Đã gửi 46 lời mời.')).toBeVisible()
    await expect(page.getByText('Bỏ qua 5 dòng lỗi hoặc đã có tài khoản.')).toBeVisible()
  })
})
