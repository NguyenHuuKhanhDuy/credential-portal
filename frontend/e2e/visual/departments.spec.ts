import { expect, test, type Page } from '@playwright/test'
import { ADMIN_EMAIL, ADMIN_PASSWORD } from '../helpers'

// Department screens drawn with the design's sample data (mocked API). Rows are hidden by hide-data.css on both sides,
// so layout, chrome and the dialogs are compared; the tree behaviour is checked with plain assertions.
const THEMES = ['light', 'dark'] as const
const STYLE = 'e2e/visual/hide-data.css'

const KD = 'd0000000-0000-4000-8000-000000000002'
const node = (
  id: number,
  name: string,
  code: string,
  depth: number,
  parentId: string | null,
  headName: string | null,
  memberCount: number,
  childCount: number,
  directMemberCount = memberCount,
) => ({
  id: `d0000000-0000-4000-8000-00000000000${id}`,
  parentId,
  name,
  code,
  depth,
  headId: headName ? `f0000000-0000-4000-8000-00000000000${id}` : null,
  headName,
  memberCount,
  directMemberCount,
  childCount,
})
const id = (n: number) => `d0000000-0000-4000-8000-00000000000${n}`
const NODES = [
  node(1, 'Ban giám đốc', 'BGD', 1, null, 'Hoàng Gia Vy', 4, 0),
  node(2, 'Kinh doanh', 'KD', 1, null, 'Trần Quốc Bảo', 46, 2, 4),
  node(3, 'Kinh doanh miền Bắc', 'KD-MB', 2, id(2), 'Lê Văn Phúc', 18, 0),
  node(4, 'Kinh doanh miền Nam', 'KD-MN', 2, id(2), 'Trịnh Anh Thư', 22, 1, 16),
  node(5, 'Nhóm đại lý', 'KD-MN-DL', 3, id(4), null, 6, 0),
  node(6, 'Công nghệ', 'CN', 1, null, 'Nguyễn Minh Anh', 32, 2, 10),
  node(7, 'Phần mềm', 'CN-PM', 2, id(6), null, 14, 0),
  node(8, 'Hạ tầng', 'CN-HT', 2, id(6), null, 8, 0),
  node(9, 'Kế toán', 'KT', 1, null, 'Bùi Thanh Tâm', 9, 0),
  node(10, 'Nhân sự', 'NS', 1, null, 'Phạm Thị Hồng', 7, 0),
  node(11, 'Vận hành', 'VH', 1, null, 'Ngô Văn Lực', 52, 0),
]
const TREE = { items: NODES, total: 11, rootCount: 6, unplaced: 98 }

const MEMBERS = [
  ['Trần Quốc Bảo', 'bao.tran@congty.vn', 'Quản lý', 'Kinh doanh', true],
  ['Lê Văn Phúc', 'phuc.le@congty.vn', 'Trưởng nhóm', 'Kinh doanh miền Bắc', false],
  ['Trịnh Anh Thư', 'thu.trinh@congty.vn', 'Trưởng nhóm', 'Kinh doanh miền Nam', false],
  ['Ngô Minh Khoa', 'khoa.ngo@congty.vn', 'Nhân viên', 'Kinh doanh miền Nam', false],
  ['Đỗ Hải Vân', 'van.do@congty.vn', 'Nhân viên', 'Kinh doanh miền Bắc', false],
  ['Lý Thanh Phong', 'phong.ly@congty.vn', 'Nhân viên', 'Nhóm đại lý', false],
].map(([fullName, email, role, department, isHead], index) => ({
  id: `e0000000-0000-4000-8000-00000000000${index + 1}`,
  fullName,
  email,
  roles: [role],
  departmentId: KD,
  department,
  isHead,
  status: 'Active',
}))

async function prepare(page: Page, theme: 'light' | 'dark', tree: unknown = TREE): Promise<void> {
  await page.addInitScript((mode) => localStorage.setItem('portal.theme', mode), theme)
  await page.route('**/me', async (route) => {
    const response = await route.fetch()
    const body = await response.json()
    if (body?.data?.preferences) {
      body.data.preferences.theme = theme
    }
    await route.fulfill({ response, json: body })
  })
  await page.route('**/api/departments/tree', (route) =>
    route.fulfill({ json: { success: true, data: tree } }),
  )
  await page.route(new RegExp(`/api/departments/${KD}$`), (route) =>
    route.fulfill({
      json: {
        success: true,
        data: { ...NODES[1], description: 'Bán hàng và chăm sóc khách hàng doanh nghiệp.', parentName: null },
      },
    }),
  )
  await page.route(new RegExp(`/api/departments/${KD}/members`), (route) =>
    route.fulfill({
      json: { success: true, data: MEMBERS, paging: { page: 1, limit: 6, totalItem: 46, totalPage: 8 } },
    }),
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

async function openList(page: Page): Promise<void> {
  await page.getByRole('navigation', { name: 'Main' }).getByRole('link', { name: 'Phòng ban' }).click()
  await expect(page.getByRole('heading', { name: 'Phòng ban', level: 1 })).toBeVisible()
  await page.getByRole('link', { name: 'Kinh doanh', exact: true }).waitFor()
}

for (const theme of THEMES) {
  test.describe(`design match, departments (${theme})`, () => {
    test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')

    test('departments list', async ({ page }) => {
      await prepare(page, theme)
      await openList(page)
      // The design shows Kinh doanh and Kinh doanh miền Nam open and Công nghệ closed.
      await page.getByRole('button', { name: 'Thu Công nghệ' }).click()
      await page.getByRole('button', { name: 'Mở Kinh doanh miền Nam' }).click()
      await settle(page)
      await expect(page).toHaveScreenshot(`departments-list-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('department detail with two members selected', async ({ page }) => {
      await prepare(page, theme)
      await page.goto(`/admin/departments/${KD}`)
      await page.getByRole('checkbox', { name: 'Chọn Ngô Minh Khoa' }).check()
      await page.getByRole('checkbox', { name: 'Chọn Đỗ Hải Vân' }).check()
      await expect(page.getByRole('region', { name: 'Thao tác hàng loạt' })).toBeVisible()
      await settle(page)
      await expect(page).toHaveScreenshot(`department-detail-${theme}-vi.png`, { stylePath: STYLE })
    })

    test('move members dialog', async ({ page }) => {
      await prepare(page, theme)
      await page.goto(`/admin/departments/${KD}`)
      await page.getByRole('checkbox', { name: 'Chọn Ngô Minh Khoa' }).check()
      await page.getByRole('checkbox', { name: 'Chọn Đỗ Hải Vân' }).check()
      await page.getByRole('button', { name: 'Chuyển sang phòng khác' }).click()
      const dialog = page.getByRole('dialog')
      await dialog.getByLabel('Chuyển sang').selectOption({ label: '—— Nhóm đại lý' })
      await dialog.getByLabel('Chuyển sang').blur()
      await settle(page)
      await expect(dialog).toHaveScreenshot(`dept-move-${theme}-vi.png`)
    })

    test('delete blocked dialog', async ({ page }) => {
      await prepare(page, theme)
      await openList(page)
      await page.getByRole('button', { name: 'Thao tác cho Kinh doanh', exact: true }).click()
      await page.getByRole('menuitem', { name: 'Xoá' }).click()
      const dialog = page.getByRole('dialog')
      await expect(dialog.getByRole('heading', { name: 'Chưa xoá được phòng “Kinh doanh”' })).toBeVisible()
      await settle(page)
      await expect(dialog).toHaveScreenshot(`dept-blocked-${theme}-vi.png`)
    })
  })
}

test.describe('department tree behaviour', () => {
  test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')

  test('search opens a collapsed branch and highlights the match', async ({ page }) => {
    await prepare(page, 'light')
    await openList(page)
    await page.getByRole('button', { name: 'Thu Công nghệ' }).click()
    await expect(page.getByRole('link', { name: 'Phần mềm' })).toHaveCount(0)
    await page.getByRole('textbox', { name: 'Tìm phòng ban' }).fill('phan mem')
    await expect(page.getByRole('link', { name: 'Phần mềm' })).toBeVisible()
    await expect(page.getByRole('button', { name: 'Thu Công nghệ' })).toBeVisible()
    await expect(page.getByRole('link', { name: 'Hạ tầng' })).toHaveCount(0)
    // Clearing the search goes back to the branch state the admin had before: Công nghệ is closed.
    await page.getByRole('textbox', { name: 'Tìm phòng ban' }).fill('')
    await expect(page.getByRole('button', { name: 'Mở Công nghệ' })).toBeVisible()
    await expect(page.getByRole('link', { name: 'Phần mềm' })).toHaveCount(0)
  })

  test('arrow keys collapse and expand a branch', async ({ page }) => {
    await prepare(page, 'light')
    await openList(page)
    const toggle = page.getByRole('button', { name: 'Thu Kinh doanh', exact: true })
    await toggle.focus()
    await page.keyboard.press('ArrowLeft')
    await expect(page.getByRole('button', { name: 'Mở Kinh doanh', exact: true })).toHaveAttribute(
      'aria-expanded',
      'false',
    )
    await expect(page.getByRole('link', { name: 'Kinh doanh miền Bắc' })).toHaveCount(0)
    await page.getByRole('button', { name: 'Mở Kinh doanh', exact: true }).focus()
    await page.keyboard.press('ArrowRight')
    await expect(page.getByRole('link', { name: 'Kinh doanh miền Bắc' })).toBeVisible()
  })

  test('expand all and collapse all', async ({ page }) => {
    await prepare(page, 'light')
    await openList(page)
    await page.getByRole('button', { name: 'Mở tất cả' }).click()
    await expect(page.getByRole('link', { name: 'Nhóm đại lý' })).toBeVisible()
    await page.getByRole('button', { name: 'Thu tất cả' }).click()
    await expect(page.getByRole('link', { name: 'Kinh doanh miền Bắc' })).toHaveCount(0)
  })

  test('search without a match shows the no-result state', async ({ page }) => {
    await prepare(page, 'light')
    await openList(page)
    await page.getByRole('textbox', { name: 'Tìm phòng ban' }).fill('zzzz')
    await expect(page.getByText('Không tìm thấy “zzzz”')).toBeVisible()
    await page.getByRole('button', { name: 'Xoá tìm kiếm' }).click()
    await expect(page.getByRole('link', { name: 'Kinh doanh', exact: true })).toBeVisible()
  })

  test('no departments shows the empty state with a create button', async ({ page }) => {
    await prepare(page, 'light', { items: [], total: 0, rootCount: 0, unplaced: 5 })
    await page.getByRole('navigation', { name: 'Main' }).getByRole('link', { name: 'Phòng ban' }).click()
    await expect(page.getByText('Chưa có phòng ban nào')).toBeVisible()
    await expect(page.getByRole('button', { name: 'Tạo phòng ban' }).first()).toBeVisible()
  })

  test('a department with only members is blocked with the members message', async ({ page }) => {
    await prepare(page, 'light')
    await openList(page)
    await page.getByRole('button', { name: 'Thao tác cho Ban giám đốc' }).click()
    await page.getByRole('menuitem', { name: 'Xoá' }).click()
    await expect(page.getByRole('heading', { name: 'Chưa xoá được phòng “Ban giám đốc”' })).toBeVisible()
    await expect(
      page.getByText('Phòng còn thành viên. Chuyển hết người sang phòng khác trước.'),
    ).toBeVisible()
  })
})
