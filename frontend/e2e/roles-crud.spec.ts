import { expect, test } from '@playwright/test'
import { ADMIN_EMAIL, ADMIN_PASSWORD, signIn } from './helpers'

test.describe('role create, edit, default and delete', () => {
  test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')

  test('full lifecycle of a custom role', async ({ page }) => {
    const name = `E2E ${Date.now().toString().slice(-8)}`
    const renamed = `${name} B`
    await signIn(page, ADMIN_EMAIL, ADMIN_PASSWORD, '/login')
    await expect(page).toHaveURL(/\/admin\//)
    await page.goto('/admin/roles')
    const table = page.getByRole('table')
    await expect(table).toBeVisible()
    const row = (text: string | RegExp) => table.getByRole('row').filter({ hasText: text })
    const detailTitle = (text: string) => page.getByRole('heading', { level: 1, name: text })

    // Create: the button stays off until a name is typed.
    await page.getByRole('button', { name: 'Tạo vai trò' }).click()
    const dialog = page.getByRole('dialog', { name: 'Tạo vai trò mới' })
    await expect(dialog.getByRole('button', { name: 'Tạo vai trò' })).toBeDisabled()
    await dialog.getByLabel(/Tên vai trò/).fill(name)
    await expect(dialog.getByText(`${name.length}/40`)).toBeVisible()
    await dialog.getByRole('button', { name: 'Chỉ site nhân viên' }).click()
    await dialog.getByRole('button', { name: 'Tạo vai trò' }).click()
    await expect(detailTitle(name)).toBeVisible()

    // A second role with the same name is refused right under the field.
    await page.getByRole('link', { name: 'Quay lại danh sách vai trò' }).click()
    await page.getByRole('button', { name: 'Tạo vai trò' }).click()
    await page.getByLabel(/Tên vai trò/).fill(name)
    await page.getByRole('dialog').getByRole('button', { name: 'Tạo vai trò' }).click()
    await expect(page.getByText(`Đã có vai trò tên “${name}”. Chọn tên khác.`)).toBeVisible()
    await page.getByRole('button', { name: 'Huỷ' }).click()

    // Edit name and where the role can be used, from the row menu.
    await page.getByRole('button', { name: `Thao tác cho vai trò ${name}` }).click()
    await page.getByRole('menuitem', { name: /Sửa tên/ }).click()
    const edit = page.getByRole('dialog', { name: `Sửa vai trò “${name}”` })
    await edit.getByLabel(/Tên vai trò/).fill(renamed)
    await edit.getByRole('button', { name: 'Cả hai site' }).click()
    await edit.getByRole('button', { name: 'Lưu thay đổi' }).click()
    await expect(row(renamed).getByText('Cả hai site')).toBeVisible()

    // Make it the default role: the old default can then be switched back.
    await page.getByRole('button', { name: `Thao tác cho vai trò ${renamed}` }).click()
    await page.getByRole('menuitem', { name: 'Đặt làm vai trò mặc định' }).click()
    await expect(row(renamed).getByText('Mặc định')).toBeVisible()

    // The default role cannot be deleted.
    await page.getByRole('button', { name: `Thao tác cho vai trò ${renamed}` }).click()
    await page.getByRole('menuitem', { name: /^Xoá vai trò/ }).click()
    await expect(page.getByRole('dialog', { name: `Chưa xoá được vai trò “${renamed}”` })).toBeVisible()
    await page.getByRole('button', { name: 'Đóng' }).click()

    // Give the default back to the staff role, then delete the custom role from its detail page.
    await page.getByRole('button', { name: 'Thao tác cho vai trò Nhân viên' }).click()
    await page.getByRole('menuitem', { name: 'Đặt làm vai trò mặc định' }).click()
    await expect(row('Nhân viên').getByText('Mặc định')).toBeVisible()

    await table.getByRole('link', { name: renamed }).click()
    await expect(detailTitle(renamed)).toBeVisible()
    await page.getByRole('button', { name: 'Thêm thao tác' }).click()
    await page.getByRole('menuitem', { name: /^Xoá vai trò/ }).click()
    await page
      .getByRole('dialog', { name: `Xoá vai trò “${renamed}”?` })
      .getByRole('button', { name: /^Xoá vai trò/ })
      .click()
    await expect(page).toHaveURL(/\/admin\/roles$/)
    await expect(table.getByRole('link', { name: renamed })).toHaveCount(0)
  })
})
