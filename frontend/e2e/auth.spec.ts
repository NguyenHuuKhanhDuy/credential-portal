import { expect, test } from '@playwright/test'
import { ADMIN_EMAIL, ADMIN_PASSWORD, signIn } from './helpers'

test.describe('authentication', () => {
  test('wrong password shows an error and stays on the login page', async ({ page }) => {
    await signIn(page, ADMIN_EMAIL, 'definitely-wrong-1A')
    await expect(page.getByRole('alert').first()).toContainText('Email hoặc mật khẩu không đúng')
    await expect(page).toHaveURL(/\/login/)
  })

  test('empty form shows field validation', async ({ page }) => {
    await page.goto('/login')
    await page.getByRole('button', { name: 'Đăng nhập' }).click()
    await expect(page.getByText('Vui lòng nhập thông tin này').first()).toBeVisible()
  })

  test('opening a protected page redirects to login and back after signing in', async ({ page }) => {
    test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')
    await page.goto('/admin/roles')
    await expect(page).toHaveURL(/\/login\?redirect=/)
    await page.getByLabel('Email công ty').fill(ADMIN_EMAIL)
    await page.locator('#login-password').fill(ADMIN_PASSWORD)
    await page.getByRole('button', { name: 'Đăng nhập' }).click()
    await expect(page).toHaveURL(/\/admin\/roles/)
  })

  test('admin sees the navigation matching the menu, can reload, and sign out', async ({ page }) => {
    test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')
    await signIn(page, ADMIN_EMAIL, ADMIN_PASSWORD)
    await expect(page).toHaveURL(/\/admin\/dashboard/)
    const nav = page.getByRole('navigation', { name: 'Main' })
    await expect(nav.getByRole('link', { name: 'Bảng điều khiển' })).toBeVisible()
    await expect(nav.getByRole('link', { name: 'Người dùng' })).toBeVisible()
    await expect(nav.getByRole('link', { name: 'Vai trò & quyền' })).toBeVisible()
    await expect(nav.getByRole('link', { name: 'Nhật ký hoạt động' })).toBeVisible()

    await page.reload()
    await expect(page).toHaveURL(/\/admin\/dashboard/)

    await page.getByText(ADMIN_EMAIL).click()
    await page.getByRole('menuitem', { name: 'Đăng xuất' }).click()
    await expect(page).toHaveURL(/\/login/)
    await page.goto('/admin/users')
    await expect(page).toHaveURL(/\/login/)
  })

  test('unknown admin path renders 404 inside the shell', async ({ page }) => {
    test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')
    await signIn(page, ADMIN_EMAIL, ADMIN_PASSWORD)
    await expect(page).toHaveURL(/\/admin\/dashboard/)
    await page.goto('/admin/does-not-exist')
    await expect(page.getByText('Không tìm thấy trang').first()).toBeVisible()
    await expect(page.getByRole('navigation', { name: 'Main' })).toBeVisible()
  })

  test('forgot password always shows the neutral confirmation screen', async ({ page }) => {
    await page.goto('/forgot-password')
    await page.getByLabel('Email công ty').fill('nobody-here@congty.vn')
    await page.getByRole('button', { name: 'Gửi liên kết đặt lại' }).click()
    await expect(page.getByRole('heading', { name: 'Kiểm tra email của bạn' })).toBeVisible()
  })
})
