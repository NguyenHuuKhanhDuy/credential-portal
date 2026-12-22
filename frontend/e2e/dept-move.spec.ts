import { expect, test, type APIRequestContext, type Page } from '@playwright/test'
import { ADMIN_EMAIL, ADMIN_PASSWORD, apiLogin, authHeader, signIn } from './helpers'

// Real API: the three ways to change a department (user page, "Thêm thành viên", "Chuyển sang phòng khác") must ask
// for a replacement head when the head moves out, and the view-only role must not see any of these controls.
test.describe('department changes with head replacement', () => {
  test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')
  test.use({ viewport: { width: 1280, height: 700 } })

  type Fixture = {
    headers: Record<string, string>
    stamp: string
    departments: Record<string, string>
    users: Record<string, { id: string; name: string; email: string }>
  }

  async function post(request: APIRequestContext, headers: Fixture['headers'], url: string, data: unknown) {
    const response = await request.post(url, { headers, data })
    const body = await response.json()
    expect(body.success, JSON.stringify(body)).toBe(true)
    return body.data as Record<string, string>
  }

  async function fixture(request: APIRequestContext): Promise<Fixture> {
    const stamp = Date.now().toString(36)
    const headers = {
      ...authHeader(await apiLogin(request, ADMIN_EMAIL, ADMIN_PASSWORD)),
      'X-Requested-With': 'portal-web',
    }
    const roles = await (await request.get('/api/roles', { headers })).json()
    const roleId = roles.data[0].id as string
    const departments: Fixture['departments'] = {}
    for (const key of ['X', 'Y', 'Z']) {
      const created = await post(request, headers, '/api/departments', {
        name: `Phòng ${key} ${stamp}`,
        code: `${key}${stamp}`.toLowerCase(),
        parentId: null,
        description: null,
      })
      departments[key] = created.id
    }
    const users: Fixture['users'] = {}
    const seed: Array<[string, string]> = [
      ['u1', 'X'],
      ['u2', 'X'],
      ['u3', 'Z'],
      ['u4', 'Z'],
    ]
    for (const [key, dept] of seed) {
      const email = `${key}.${stamp}@congty.vn`
      const name = `Người ${key.toUpperCase()} ${stamp}`
      const invited = await post(request, headers, '/api/users/invite', {
        email,
        fullName: name,
        departmentId: departments[dept],
        roleIds: [roleId],
      })
      users[key] = { id: invited.userId, name, email }
    }
    for (const [dept, head] of [
      ['X', 'u1'],
      ['Z', 'u3'],
    ]) {
      const current = await (await request.get(`/api/departments/${departments[dept]}`, { headers })).json()
      const put = await request.put(`/api/departments/${departments[dept]}`, {
        headers,
        data: {
          name: current.data.name,
          code: current.data.code,
          description: null,
          parentId: null,
          headUserId: users[head].id,
        },
      })
      expect(put.ok(), await put.text()).toBe(true)
    }
    return { headers, stamp, departments, users }
  }

  async function headOf(request: APIRequestContext, f: Fixture, key: string): Promise<string | null> {
    const body = await (
      await request.get(`/api/departments/${f.departments[key]}`, { headers: f.headers })
    ).json()
    return (body.data.headId as string | null) ?? null
  }

  async function login(page: Page): Promise<void> {
    await signIn(page, ADMIN_EMAIL, ADMIN_PASSWORD)
    await expect(page).toHaveURL(/\/admin\//)
  }

  test('user page: the head must name a successor; the dialog fits a 700px window', async ({
    page,
    request,
  }) => {
    const f = await fixture(request)
    await login(page)
    await page.goto(`/admin/users/${f.users.u1.id}`)
    await page.getByRole('button', { name: 'Đổi phòng ban', exact: true }).click()
    const dialog = page.getByRole('dialog')
    await dialog.getByLabel(/^Phòng ban mới/).selectOption({ label: `Phòng Y ${f.stamp}` })

    const head = dialog.getByLabel(/sau khi .* chuyển đi/)
    await expect(head).toBeVisible()
    await expect(head).toHaveValue(f.users.u2.id)
    await expect(dialog.getByRole('row', { name: /Vị trí trong phòng/ })).toContainText('Trưởng phòng')
    await expect(dialog.getByText('Vai trò không đổi.')).toBeVisible()

    const footer = await dialog.locator('.ui-dialog__footer').boundingBox()
    expect((footer?.y ?? 0) + (footer?.height ?? 0)).toBeLessThanOrEqual(700)

    await dialog.getByRole('button', { name: `Chuyển sang Phòng Y ${f.stamp}` }).click()
    await expect(page.getByText(`Đã chuyển ${f.users.u1.name} sang Phòng Y ${f.stamp}`)).toBeVisible()
    expect(await headOf(request, f, 'X')).toBe(f.users.u2.id)
  })

  test('department page: "Thêm thành viên" and "Chuyển sang phòng khác" ask for the successor too', async ({
    page,
    request,
  }) => {
    const f = await fixture(request)
    await login(page)

    // Adding the head of X to Y: X keeps u2 only, so the successor can be u2 or nobody; choose nobody.
    await page.goto(`/admin/departments/${f.departments.Y}`)
    await page.getByRole('button', { name: 'Thêm thành viên' }).click()
    const add = page.getByRole('dialog')
    await add.getByRole('textbox', { name: 'Tìm người để thêm' }).fill(f.users.u1.email)
    await expect(add.getByText(`Hiện ở: Phòng X ${f.stamp}`)).toBeVisible()
    await add.getByRole('checkbox', { name: `Chọn ${f.users.u1.name}` }).check()
    const addHead = add.getByLabel(/sau khi .* chuyển đi/)
    await expect(addHead).toHaveValue(f.users.u2.id)
    await addHead.selectOption({ label: 'Để trống' })
    await add.getByRole('button', { name: 'Thêm 1 người' }).click()
    await expect(page.getByText(`Đã chuyển 1 người sang Phòng Y ${f.stamp}`)).toBeVisible()
    expect(await headOf(request, f, 'X')).toBeNull()

    // Someone already in Y is not offered again.
    await page.getByRole('button', { name: 'Thêm thành viên' }).click()
    await page.getByRole('dialog').getByRole('textbox', { name: 'Tìm người để thêm' }).fill(f.users.u1.email)
    await expect(page.getByRole('dialog').getByText('Không có người nào để thêm.')).toBeVisible()
    await page.getByRole('dialog').getByRole('button', { name: 'Huỷ' }).click()

    // Moving the head of Z out with the selection: u4 becomes the new head.
    await page.goto(`/admin/departments/${f.departments.Z}`)
    await page.getByRole('checkbox', { name: `Chọn ${f.users.u3.name}` }).check()
    await page.getByRole('button', { name: 'Chuyển sang phòng khác' }).click()
    const move = page.getByRole('dialog')
    await move.getByLabel(/^Chuyển sang/).selectOption({ label: `Phòng Y ${f.stamp}` })
    const moveHead = move.getByLabel(/sau khi .* chuyển đi/)
    await moveHead.selectOption({ label: f.users.u4.name })
    await move.getByRole('button', { name: 'Chuyển 1 người' }).click()
    await expect(page.getByText(`Đã chuyển 1 người sang Phòng Y ${f.stamp}`)).toBeVisible()
    expect(await headOf(request, f, 'Z')).toBe(f.users.u4.id)
  })

  test('the API refuses to move a head without a decision', async ({ request }) => {
    const f = await fixture(request)
    const refused = await request.post(`/api/departments/${f.departments.Y}/move-members`, {
      headers: f.headers,
      data: { userIds: [f.users.u1.id] },
    })
    expect(refused.status()).toBe(400)
    expect((await refused.json()).errorMessageCode).toBe('DEPARTMENT_HEAD_REPLACEMENT_REQUIRED')
  })

  test('view-only role: no write controls, a "Chỉ xem" badge instead', async ({ page, request }) => {
    const f = await fixture(request)
    await page.route(/\/me$/, async (route) => {
      const response = await route.fetch()
      const body = await response.json()
      body.data.permissions = ['users.view', 'departments.view', 'roles.view']
      await route.fulfill({ response, json: body })
    })
    await login(page)

    await page.goto('/admin/users')
    await expect(page.getByRole('heading', { name: 'Người dùng', level: 1 })).toBeVisible()
    await expect(page.getByText('Chỉ xem', { exact: true })).toBeVisible()
    await expect(page.getByRole('button', { name: 'Mời người dùng' })).toHaveCount(0)
    await expect(page.getByRole('button', { name: 'Xuất CSV' })).toHaveCount(0)
    await expect(page.getByRole('checkbox')).toHaveCount(0)
    await expect(page.getByRole('button', { name: /^Thao tác cho/ })).toHaveCount(0)

    await page.goto(`/admin/users/${f.users.u1.id}`)
    await expect(page.getByRole('heading', { name: f.users.u1.name, level: 1 })).toBeVisible()
    await expect(page.getByText('Chỉ xem', { exact: true })).toBeVisible()
    await expect(page.getByRole('button', { name: 'Đổi phòng ban' })).toHaveCount(0)
    await expect(page.getByRole('button', { name: 'Đổi vai trò' })).toHaveCount(0)
    await expect(page.getByRole('button', { name: 'Thao tác khác với tài khoản' })).toHaveCount(0)

    await page.goto('/admin/departments')
    await expect(page.getByText('Chỉ xem', { exact: true })).toBeVisible()
    await expect(page.getByRole('button', { name: 'Tạo phòng ban' })).toHaveCount(0)

    await page.goto(`/admin/departments/${f.departments.X}`)
    await expect(page.getByRole('heading', { name: `Phòng X ${f.stamp}`, level: 1 })).toBeVisible()
    await expect(page.getByText('Chỉ xem', { exact: true })).toBeVisible()
    await expect(page.getByRole('button', { name: 'Thêm thành viên' })).toHaveCount(0)
    await expect(page.getByRole('checkbox')).toHaveCount(0)

    await page.goto('/admin/audit')
    await expect(page.getByRole('heading', { name: 'Bạn chưa có quyền xem trang này' })).toBeVisible()
  })
})
