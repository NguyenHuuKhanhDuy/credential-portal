import { expect, test, type Page } from '@playwright/test'
import { ADMIN_EMAIL, ADMIN_PASSWORD } from '../helpers'

// Compares the running app with reference images rendered from the design files (see capture-design.mjs).
const THEMES = ['light', 'dark'] as const

async function prepare(page: Page, theme: 'light' | 'dark'): Promise<void> {
  await page.addInitScript((mode) => localStorage.setItem('portal.theme', mode), theme)
  await page.emulateMedia({ reducedMotion: 'reduce' })
}

async function settle(page: Page): Promise<void> {
  await page.addStyleTag({
    content: '*{animation:none!important;transition:none!important;caret-color:transparent!important}',
  })
  await page.evaluate(() => document.fonts.ready)
}

for (const theme of THEMES) {
  test.describe(`design match (${theme})`, () => {
    test('invite', async ({ page }) => {
      await prepare(page, theme)
      await page.route('**/auth/invitation', (route) =>
        route.fulfill({
          json: {
            success: true,
            data: {
              email: 'lan.vo@congty.vn',
              fullName: 'Võ Ngọc Lan',
              status: 'valid',
              validDays: 7,
              expiresAt: '2026-12-25T00:00:00Z',
            },
          },
        }),
      )
      await page.goto('/accept-invite?token=x')
      await page.locator('#new-password').fill('Sapa-2026-mua')
      await page.locator('#confirm-password').focus()
      await settle(page)
      await expect(page).toHaveScreenshot(`invite-${theme}-vi.png`)
    })

    test('invite expired', async ({ page }) => {
      await prepare(page, theme)
      await page.route('**/auth/invitation', (route) =>
        route.fulfill({
          json: {
            success: true,
            data: {
              email: 'lan.vo@congty.vn',
              fullName: 'Võ Ngọc Lan',
              status: 'expired',
              validDays: 7,
              expiresAt: '2026-12-10T00:00:00Z',
            },
          },
        }),
      )
      await page.goto('/accept-invite?token=x')
      await page.getByRole('heading', { name: 'Lời mời đã hết hạn' }).waitFor()
      await settle(page)
      await expect(page).toHaveScreenshot(`invite-expired-${theme}-vi.png`)
    })

    test('login maintenance notice', async ({ page }) => {
      await prepare(page, theme)
      await page.route('**/system/status', (route) =>
        route.fulfill({
          json: {
            success: true,
            data: {
              inMaintenance: false,
              maintenance: { startsAt: '2026-12-19T15:00:00Z', endsAt: '2026-12-19T16:00:00Z' },
            },
          },
        }),
      )
      await page.goto('/login')
      await page.getByText('Trong giờ này bạn chưa đăng nhập được.').waitFor()
      await settle(page)
      await expect(page).toHaveScreenshot(`login-maintenance-${theme}-vi.png`)
    })

    test(`login`, async ({ page }) => {
      await prepare(page, theme)
      await page.goto('/login')
      await settle(page)
      await expect(page).toHaveScreenshot(`login-${theme}-vi.png`)
    })

    test(`login error`, async ({ page }) => {
      await prepare(page, theme)
      await page.goto('/login')
      await page.getByLabel('Email công ty').fill(ADMIN_EMAIL)
      await page.locator('#login-password').fill('wrong-Pass-1')
      await page.getByRole('button', { name: 'Đăng nhập' }).click()
      await page.getByRole('alert').first().waitFor()
      await settle(page)
      await expect(page).toHaveScreenshot(`login-error-${theme}-vi.png`)
    })

    test(`forgot password`, async ({ page }) => {
      await prepare(page, theme)
      await page.goto('/forgot-password')
      await settle(page)
      await expect(page).toHaveScreenshot(`forgot-${theme}-vi.png`)
    })

    test(`forgot password sent`, async ({ page }) => {
      await prepare(page, theme)
      await page.goto('/forgot-password')
      await page.getByLabel('Email công ty').fill('an.nguyen@congty.vn')
      await page.getByRole('button', { name: 'Gửi liên kết đặt lại' }).click()
      await page.getByRole('heading', { name: 'Kiểm tra email của bạn' }).waitFor()
      await settle(page)
      await expect(page).toHaveScreenshot(`forgot-sent-${theme}-vi.png`)
    })

    // Masked on purpose: header nav entries are placeholders in the design, the user name is sample data,
    // and the settings menu still lacks the Profile and Notifications entries (no backend for them yet).
    test(`settings without 2FA`, async ({ page }) => {
      test.skip(!ADMIN_PASSWORD, 'E2E_ADMIN_PASSWORD not set')
      await prepare(page, theme)
      // The account's stored preference wins over localStorage after sign-in, so pin it to the theme under test.
      await page.route('**/me', async (route) => {
        const response = await route.fetch()
        const body = await response.json()
        if (body?.data?.preferences) {
          body.data.preferences.theme = theme
        }
        await route.fulfill({ response, json: body })
      })
      await page.goto('/login')
      await page.getByLabel('Email công ty').fill(ADMIN_EMAIL)
      await page.locator('#login-password').fill(ADMIN_PASSWORD)
      await page.getByRole('button', { name: 'Đăng nhập' }).click()
      await expect(page).toHaveURL(/\/admin\//)
      await page.goto('/settings/security')
      await page.getByRole('heading', { name: 'Cài đặt', level: 1 }).waitFor()
      await settle(page)
      await expect(page).toHaveScreenshot(`settings-no2fa-${theme}-vi.png`, {
        stylePath: 'e2e/visual/hide.css',
      })
    })
  })
}
