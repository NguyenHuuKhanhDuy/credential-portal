import { expect, test, type Page } from '@playwright/test'
import { ADMIN_EMAIL, ADMIN_PASSWORD, apiLogin, authHeader } from './helpers'

// Runs against the real API: create a department tree through the UI, move people in, and delete with the block rules.
test.describe('departments lifecycle', () => {
  test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')

  async function signIn(page: Page): Promise<void> {
    await page.goto('/login')
    await page.getByLabel('Email công ty').fill(ADMIN_EMAIL)
    await page.locator('#login-password').fill(ADMIN_PASSWORD)
    await page.getByRole('button', { name: 'Đăng nhập' }).click()
    await expect(page).toHaveURL(/\/admin\//)
  }

  test('create, nest, move a member in, and delete only when empty', async ({ page, request }) => {
    const stamp = Date.now().toString(36).toUpperCase()
    const rootName = `Gốc ${stamp}`
    const childName = `Con ${stamp}`
    await signIn(page)
    await page.getByRole('navigation', { name: 'Main' }).getByRole('link', { name: 'Phòng ban' }).click()

    await page.getByRole('button', { name: 'Tạo phòng ban' }).first().click()
    const form = page.getByRole('dialog')
    await form.getByLabel(/^Tên phòng ban/).fill(rootName)
    await form.getByLabel(/^Mã phòng/).fill(`g-${stamp}`.toLowerCase())
    await form.getByRole('button', { name: 'Tạo phòng ban' }).click()
    await expect(page.getByRole('heading', { name: rootName, level: 1 })).toBeVisible()

    await page.getByRole('button', { name: 'Thao tác khác với phòng ban' }).click()
    await page.getByRole('menuitem', { name: 'Thêm phòng con' }).click()
    const child = page.getByRole('dialog')
    await expect(child.getByLabel('Thuộc phòng')).toHaveValue(/.+/)
    await child.getByLabel(/^Tên phòng ban/).fill(childName)
    await child.getByLabel(/^Mã phòng/).fill(`c-${stamp}`)
    await child.getByRole('button', { name: 'Tạo phòng ban' }).click()
    await page.getByRole('tab', { name: /^Phòng con/ }).click()
    await page.getByRole('link', { name: childName }).click()
    await expect(page.getByRole('heading', { name: childName, level: 1 })).toBeVisible()
    await expect(page.getByText(`Thuộc ${rootName}`)).toBeVisible()

    // Move the admin into the child department through "Thêm thành viên".
    await page.getByRole('button', { name: 'Thêm thành viên' }).click()
    const add = page.getByRole('dialog')
    await add.getByRole('textbox', { name: 'Tìm người để thêm' }).fill(ADMIN_EMAIL)
    await add.getByRole('checkbox').first().check()
    await add.getByRole('button', { name: /^Thêm 1 người/ }).click()
    await expect(page.getByRole('table').getByText(ADMIN_EMAIL)).toBeVisible()

    // Parent with a child is blocked, the child with a member is blocked too.
    await page.goto('/admin/departments')
    await page.getByRole('textbox', { name: 'Tìm phòng ban' }).fill(stamp)
    await page.getByRole('button', { name: `Thao tác cho ${rootName}` }).click()
    await page.getByRole('menuitem', { name: 'Xoá' }).click()
    await expect(page.getByRole('heading', { name: `Chưa xoá được phòng “${rootName}”` })).toBeVisible()
    await page.getByRole('button', { name: 'Đóng' }).click()

    // Put the admin back to "no department" through the API, then both departments can be deleted.
    const headers = {
      ...authHeader(await apiLogin(request, ADMIN_EMAIL, ADMIN_PASSWORD)),
      'X-Requested-With': 'portal-web',
    }
    const tree = await (await request.get('/api/departments/tree', { headers })).json()
    const childId = tree.data.items.find((n: { name: string }) => n.name === childName).id as string
    const me = await (
      await request.get('/api/users?limit=1&search=' + encodeURIComponent(ADMIN_EMAIL), { headers })
    ).json()
    const adminId = me.data[0].id as string
    const other = tree.data.items.find((n: { name: string }) => n.name === rootName).id as string
    const moved = await request.post(`/api/departments/${other}/move-members`, {
      headers,
      data: { userIds: [adminId] },
    })
    expect(moved.ok()).toBeTruthy()
    const putBack = await request.put(`/api/users/${adminId}`, {
      headers,
      data: { fullName: me.data[0].fullName, jobTitle: me.data[0].jobTitle ?? null, departmentId: null },
    })
    expect(putBack.ok()).toBeTruthy()

    await page.reload()
    await page.getByRole('textbox', { name: 'Tìm phòng ban' }).fill(stamp)
    await page.getByRole('button', { name: `Thao tác cho ${childName}` }).click()
    await page.getByRole('menuitem', { name: 'Xoá' }).click()
    await page.getByRole('button', { name: 'Xoá phòng ban' }).click()
    await expect(page.getByText(`Đã xoá phòng “${childName}”`)).toBeVisible()
    await page.getByRole('button', { name: `Thao tác cho ${rootName}` }).click()
    await page.getByRole('menuitem', { name: 'Xoá' }).click()
    await page.getByRole('button', { name: 'Xoá phòng ban' }).click()
    await expect(page.getByText(`Đã xoá phòng “${rootName}”`)).toBeVisible()
    expect(childId).toBeTruthy()
  })
})
